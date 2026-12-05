import React from "react";
import {
  autoHealActive,
  canAffordTrain,
  countBuilding,
  healTicks,
  healTicksLeft,
  listHealing,
  listTroopPosts,
  listTraining,
  listUnitTypes,
  listRosterUnitTypes,
  isCultureUnit,
  cultureUnitGate,
  playerCultureUnitId,
  getUnitType,
  getCulture,
  playerCultureId,
  trainCostMultiplier,
  trainDurationTicks,
  trainingQueueCap,
  tryCancelTraining,
  troopWounded,
  tryTrain,
  tryTreatWounded,
  tryHireChampion,
  tryHireMercs,
  tryNameChampion,
  championName,
  tryFoodLevy,
  levyTicksLeft,
  unitUnlocked,
  type GameState,
} from "@second-crown/sim";
import { ArmyVisual } from "../ArmyVisual";
import { MarshalCard } from "../MarshalCard";
import { UpkeepLine } from "../UpkeepLine";
import { UnitCard } from "../hud/UnitCard";
import { unitStatusRows, jobProgress } from "../hud/UnitStatus";
import type { ActFn } from "../game/useGameEngine";
import { flashAction } from "../hud/ActionFlash";
import { TrainingPace, lockNote } from "../TrainingPace";
import { TrainingProgressLine } from "../hud/TrainingProgressLine";
import { UnitUnlockExpander } from "../hud/UnitUnlockExpander";
import { UnitWaitingList, resolveUnitWaiting, resolveUnitWaitingBadge } from "../hud/UnitWaitingList";
import { Fold } from "../hud/Fold";
import { UpkeepPace } from "../UpkeepPace";
import "../hud/barracks-hourglass.css";
import { InfirmaryHealLine } from "../InfirmaryHealLine";
import { BandagePip } from "../hud/BandagePip";
import { starvationNote } from "../projection";
import { ArmyStarvationNotice, resolveUnitStarveRisk } from "../hud/StarvationCue";

export function ArmyTab(props: {
  state: GameState | undefined;
  act: ActFn;
  trainQty: number;
  setTrainQty: (n: number) => void;
}) {
  const { state, act, trainQty, setTrainQty } = props;
  // Base roster, this crown's own culture unit, and the ironclad. Other kits' units stay off the tab.
  const unitTypes = state ? listRosterUnitTypes(state) : listUnitTypes().filter((u) => !isCultureUnit(u.id));
  const kitUnit = state ? getUnitType(playerCultureUnitId(state)) : undefined;
  const trainMult = state ? trainCostMultiplier(state) : 1;
  const barracksN = state ? countBuilding(state, "barracks") : 0;
  const stablesN = state ? countBuilding(state, "stables") : 0;
  const rangeN = state ? countBuilding(state, "archery_range") : 0;
  const shopN = state ? countBuilding(state, "siege_workshop") : 0;
  const halls = state ? countBuilding(state, "infirmary") : 0;
  const hasChamp = state?.units.some((u) => u.realmId === "player" && u.typeId === "champion");
  const [cname, setCname] = React.useState(state ? championName(state) : "");
  const levyWait = state ? levyTicksLeft(state) : 0;
  const posts = state ? listTroopPosts(state) : [];
  const wounded = state ? troopWounded(state) : 0;
  const queue = state ? listTraining(state, "player") : [];
  const cap = state ? trainingQueueCap(state) : 2;
  const beds = halls * 10;
  const healing = state ? listHealing(state).length : 0;
  const isAutoHealing = state ? autoHealActive(state) : false;
  const isActivelyHealing = isAutoHealing || healing > 0;
  const healLeft = state ? healTicksLeft(state) : 0;
  const healSec = state ? healTicks(state) / 10 : undefined;
  const powerMax = unitTypes.reduce((m, u) => Math.max(m, u.power), 0);
  const queueFull = queue.length >= cap;
  const starve = state ? starvationNote(state) : null;
  const unitWaiting = resolveUnitWaiting(state);

  return (
    <>
      <div className="sc-army-toolbar">
        {[1, 5, 10].map((q) => (
          <button key={q} type="button" onClick={() => setTrainQty(q)}>
            x{q}
          </button>
        ))}
        <span style={{ fontSize: 12 }}>
          {barracksN ? ` Barracks −5% each (now ${Math.round((1 - trainMult) * 100)}% off base)` : " Raise Barracks on Kingdom for cheaper levies."}
          {stablesN ? " · Stables −10% cavalry/knights/lancers" : ""}
          {rangeN ? " · Range −10% archers/rangers" : ""}
          {shopN ? " · Workshop −15% siege" : ""}
        </span>
      </div>
      <TrainingPace state={state} />
      <TrainingProgressLine state={state} />
      <UnitUnlockExpander state={state} />
      <UpkeepPace state={state} />
      <ArmyStarvationNotice state={state} noteOverride={starve} />
      <div className="sc-unit-grid">
        {unitTypes.map((u) => {
          const ticks = state ? trainDurationTicks(state, u.id, trainQty) : u.trainTicks * trainQty;
          const open = !state || unitUnlocked(state, u.id);
          const lock = lockNote(u.id);
          const affordable = !!state && canAffordTrain(state, u.id, trainQty);
          const post = posts.find((p) => p.typeId === u.id);
          const jobs = queue.filter((j) => j.typeId === u.id);
          const first = jobs[0];
          const status = unitStatusRows({
            power: u.power,
            powerMax,
            home: post?.home ?? 0,
            away: (post?.marching ?? 0) + (post?.gathering ?? 0),
            costText: Object.entries(u.cost).map(([k, v]) => `${v} ${k}`).join(" · "),
            ticks,
            qty: trainQty,
            open,
            lock,
            affordable,
            queueFull,
            drilling: jobs.reduce((n, j) => n + j.count, 0),
            drillProgress: state && first ? jobProgress(state.meta.tick, first.startedTick, first.doneTick) : undefined,
          });
          return (
            <UnitCard
              key={u.id}
              typeId={u.id}
              name={u.name}
              power={u.power}
              cost={u.cost}
              blurb={u.blurb}
              ticks={ticks}
              tier={u.tier}
              qty={trainQty}
              open={open}
              lock={lock}
              affordable={!!state && canAffordTrain(state, u.id, trainQty)}
              status={status}
              wounded={u.id === "militia" ? wounded : 0}
              healing={u.id === "militia" ? isActivelyHealing : false}
              starveRisk={resolveUnitStarveRisk(starve?.state ?? null, u.id, post?.home ?? 0)}
              waitingState={resolveUnitWaitingBadge(unitWaiting, u.id)}
              onTrain={() =>
                act((st) => {
                  if (!unitUnlocked(st, u.id)) return lock;
                  const ok = tryTrain(st, { typeId: u.id, count: trainQty });
                  if (ok) flashAction("train");
                  return ok ? `Queued ${trainQty} ${u.name}.` : queueFull ? "Barracks queue is full. Raise the Keep." : "Cannot afford that levy.";
                })
              }
            />
          );
        })}
      </div>
      <p style={{ fontSize: 12, opacity: 0.75, marginTop: 6 }}>
        Cavalry, knights, outriders, and lancers need Horse lore. Siege needs Siege craft. Rangers need Fieldcraft. Banners need Drill. Wardens need Screening. All start on the Crown lectern.
      </p>
      {state && kitUnit ? (
        <p style={{ fontSize: 12, opacity: 0.75, marginTop: 6 }} data-culture-unit-note={kitUnit.id}>
          Culture unit: {getCulture(playerCultureId(state)).name} crowns drill the {kitUnit.name} ({cultureUnitGate(kitUnit.id)?.origin} halls). Ironclads are Iron March plate, copied once Fortification is studied.
        </p>
      ) : null}
      <p style={{ fontSize: 12, opacity: 0.7, marginTop: 8 }}>Hover a unit for its role. Costs shown are per unit, before discounts. Cancel refunds the unused fraction. Food levy and mercenaries still arrive at once.</p>
      <Fold
        id="army-yard"
        noisy
        title="Barracks, posts & levies"
        summary={`${queue.length}/${cap} drilling · ${posts.length} posted${wounded > 0 ? ` · ${wounded} wounded` : ""}`}
      >
      <div className="sc-work-grid">
        <div className={["sc-work-card", queue.length > 0 ? "is-staffed" : "is-empty"].join(" ")}>
          <div className="sc-work-head">
            <span className="sc-work-name">Barracks queue</span>
            <span className="sc-work-level">
              {queue.length > 0 && <span className="sc-barracks-hourglass" aria-hidden="true" />}
              {queue.length}/{cap}
            </span>
          </div>
          {queue.length === 0 ? (
            <div className="sc-work-status">No companies drilling.</div>
          ) : null}
          {queue.map((job) => {
            const left = state ? Math.max(0, job.doneTick - state.meta.tick) : 0;
            const waiting = state ? job.startedTick > state.meta.tick : false;
            return (
              <div key={job.id} className="sc-work-foot">
                <span className="sc-work-status">
                  {job.count} {job.typeId} · {waiting ? "waiting" : `${Math.ceil(left / 10)}s left`}
                </span>
                <button
                  type="button"
                  className="sc-work-btn"
                  onClick={() =>
                    act((st) => (tryCancelTraining(st, job.id) ? "Levy dismissed. Unused stores returned." : "That order already left the yard."))
                  }
                >
                  Cancel
                </button>
              </div>
            );
          })}
          <div className="sc-work-perks">Keep I holds two slots; Keep II opens a third.</div>
        </div>
        <div className={["sc-work-card", posts.length > 0 ? "is-staffed" : "is-empty"].join(" ")}>
          <div className="sc-work-head">
            <span className="sc-work-name">Posts</span>
            <span className="sc-work-level">{posts.length} kinds</span>
          </div>
          {posts.length === 0 ? <div className="sc-work-status">No companies raised.</div> : null}
          {posts.map((p) => (
            <div key={p.typeId} className="sc-work-perks">
              {p.typeId}: home {p.home} · marching {p.marching} · gathering {p.gathering}
            </div>
          ))}
          <UnitWaitingList state={state} compact />
        </div>
        <div className={["sc-work-card", wounded > 0 && halls < 1 ? "is-scarred" : isActivelyHealing ? "is-staffed is-healing" : "is-empty"].join(" ")}>
          <div className="sc-work-head">
            <span style={{ display: "inline-flex", alignItems: "center" }}>
              <span className="sc-work-art sc-wounded-chip-art" style={{ pointerEvents: "none", display: "inline-flex" }}>
                <BandagePip size={20} wounded={wounded > 0} active={isActivelyHealing} />
              </span>
              <span className="sc-work-name">Wounded</span>
            </span>
            <span className="sc-work-level">{wounded}</span>
          </div>
          <div className="sc-work-status">
            {halls > 0 ? `Infirmary ${halls} (${beds} beds)` : "No Infirmary"}
            {healing > 0 ? ` · treating ${healing} · next in ${Math.ceil(healLeft / 10)}s` : ""}
          </div>
          <InfirmaryHealLine state={state} />
          {wounded > 0 && halls < 1 ? (
            <div className="sc-work-perks">Raise an Infirmary on Kingdom. Half of home losses go to beds instead of the grave.</div>
          ) : null}
          <div className="sc-work-foot">
            <span className="sc-work-where">4 food{healSec !== undefined ? ` · ${healSec}s` : ""}</span>
            <button
              type="button"
              className="sc-work-btn"
              disabled={!state || wounded < 1}
              onClick={() =>
                act((st) =>
                  tryTreatWounded(st)
                    ? `One wounded taken to a cot. 4 food. Back as militia in ${healTicks(st) / 10}s.`
                    : wounded < 1
                      ? "No wounded."
                      : "Need 4 food."
                )
              }
            >
              {wounded < 1 ? "Treat (need wounded)" : healSec !== undefined ? `Treat 1 (${healSec}s)` : "Treat 1"}
            </button>
          </div>
        </div>
        <UpkeepLine state={state} />
        <div className="sc-work-card is-empty">
          <div className="sc-work-head">
            <span className="sc-work-name">Quick levies</span>
            <span className="sc-work-level">arrive at once</span>
          </div>
          <button
            type="button"
            className="sc-work-btn"
            disabled={!state || levyWait > 0}
            onClick={() => act((st) => (tryFoodLevy(st) ? "Four militia raised from the stores." : "Need 20 food, or the levy is tired."))}
          >
            {levyWait > 0 ? `Food levy in ${Math.ceil(levyWait / 10)}s` : "Food levy (20 food, +4 militia)"}
          </button>
          <button
            type="button"
            className="sc-work-btn"
            disabled={!state || hasChamp}
            onClick={() => act((st) => (tryHireChampion(st) ? "A champion takes your coin." : "Need 80 gold and 40 food, or you already have one."))}
          >
            {hasChamp ? `Champion: ${state ? championName(state) : ""}` : "Hire champion (80 gold, 40 food, pwr 18)"}
          </button>
          <button
            type="button"
            className="sc-work-btn"
            onClick={() => act((st) => (tryHireMercs(st) ? "Eight mercenaries join the line." : "Need 30 gold."))}
          >
            Hire mercenaries (30 gold, +8 militia)
          </button>
        </div>
      </div>
      {hasChamp ? (
        <div style={{ display: "flex", gap: 6, marginTop: 6 }}>
          <input value={cname} maxLength={24} onChange={(e) => setCname(e.target.value)} />
          <button type="button" onClick={() => act((st) => (tryNameChampion(st, cname) ? `The host knows ${cname.trim()}.` : "Name the champion."))}>
            Name champion
          </button>
        </div>
      ) : null}
      </Fold>
      <Fold id="army-host" noisy title="Marshal & Host" summary="Command and formation">
        <MarshalCard state={state} act={act} />
        <h3>Your Host</h3>
        <ArmyVisual state={state} realmId="player" />
      </Fold>
    </>
  );
}
