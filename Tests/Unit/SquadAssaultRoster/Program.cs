using SAIN.BotController.Classes;
using SAIN.Components;
using SAIN.Preset.Shared.Enums;
using SAIN.Preset.Shared.Models.Preset.Personalities;
using SAIN.SAINComponent.Classes.Decision;
using UnityEngine;
using UnityEngine.AI;
int checks = 0;
void Check(bool ok,string detail) { if (!ok) throw new Exception(detail); checks++; }
var squad=new Squad();
BotComponent Add(string id) { var bot=new BotComponent(id,squad); squad.Members[id]=bot; return bot; }
var one=Add("one"); var two=Add("two"); var three=Add("three"); var rear=Add("rear");
rear.Personality=EPersonality.None; three.Personality=EPersonality.Custom;
SAINPlugin.LoadedPreset.AssaultChance[EPersonality.None]=0;
var assault=new ObservedSquadAssault();
Time.time=5;
bool Assigned(BotComponent b) => assault.TryDecision(b,b.GoalEnemy,out _);
Check(Assigned(one) && Assigned(two) && Assigned(three), "Initial roles");
Check(assault.Reason=="hurt", "Recent injury survives formation for live and replay consumers");
Check(three.Chance==.5 && rear.Chance==0 && assault.TryDecision(rear,rear.GoalEnemy,out var hold) && hold==ESquadDecision.HoldPositions,"Missing versus explicit zero");
two.GoalEnemy.PathToEnemyStatus=NavMeshPathStatus.PathPartial;
Check(!Assigned(two) && !assault.HasRole(two,two.GoalEnemy) && Assigned(three),"One cached route lost while two attackers remain");
two.GoalEnemy.PathToEnemyStatus=NavMeshPathStatus.PathComplete; two.Low=true;
Check(!Assigned(two) && !assault.HasRole(two,two.GoalEnemy),"Cached assault loses ammunition");
two.Low=false; Check(Assigned(two),"Member is eligible again");
var replacement=Add("two");
Check(!Assigned(two) && !Assigned(replacement) && !assault.HasRole(replacement,replacement.GoalEnemy),"Same ID and same size cannot inherit a role");
three.BotsGroup=new object();
Check(!Assigned(three) && !Assigned(one),"Group transfer leaves fewer than two attackers");
var willingness=new SquadAssaultWillingness(); int rolls=0;
double Draw()=>++rolls==1 ? .2 : .8;
Check(willingness.Accept("target",0,.5,0,Draw,squad) && willingness.Accept("target",1,.5,0,Draw,squad) && rolls==1,"Member verdict is stable");
Check(!willingness.Accept("target",2,.5,0,Draw,new object()) && rolls==2,"A new EFT group draws again");
// Replay the order that interrupted a safe pass on Customs. Keep the opportunity
// unchanged while varying only the active personal decision and threat.
var pair=new Squad();
pair.LeaderComponent=new BotComponent("leader",pair);
var waiting=new BotComponent("wing",pair);
var orders=new SquadDecisionClass(waiting);
var contact=waiting.GoalEnemy;
contact.EnemyPlayer.IsInPronePose=true;
bool Push() => orders.GetDecision(out var decision,contact) && decision==ESquadDecision.PushSuppressedEnemy;
waiting.CurrentCombatDecision=ECombatDecision.Freeze;
Check(Push(),"an unrelated freeze does not block the order");
waiting.SafePass=contact;
Check(!orders.GetDecision(out var order,contact) && order==ESquadDecision.None,"let the same safe contact pass");
waiting.IsUnderFire=true;
Check(Push(),"immediate danger releases the personal wait");
waiting.IsUnderFire=false;
waiting.SafePass=new();
Check(Push(),"another contact cannot inherit the wait");
waiting.SafePass=contact;
waiting.CurrentCombatDecision=ECombatDecision.Retreat;
Check(Push(),"a separate withdrawal does not acquire let-pass priority");

// A squadmate that reloads or heals gets covering fire
ESquadDecision Order(Action<BotComponent,BotComponent> change=null)
{
    var team=new Squad();
    var mate=new BotComponent("mate",team) { CurrentCombatDecision=ECombatDecision.SeekCover,CurrentSelfDecision=ESelfActionType.Reload };
    var helper=new BotComponent("helper",team);
    team.LeaderComponent=mate; team.Members["mate"]=mate; team.Members["helper"]=helper;
    mate.GoalEnemy=helper.GoalEnemy=new() { Seen=true,TimeSinceSeen=11,SuppressionTarget=new() };
    mate.CanRushEnemyReloadHeal=helper.CanRushEnemyReloadHeal=false;
    change?.Invoke(helper,mate);
    new SquadDecisionClass(helper).GetDecision(out var decision,helper.GoalEnemy);
    return decision;
}
Check(Order()==ESquadDecision.Suppress,"cover a reload");
Check(Order((_,m)=>m.CurrentSelfDecision=ESelfActionType.FirstAid)==ESquadDecision.Suppress,"cover first aid");
Check(Order((_,m)=>m.CurrentSelfDecision=ESelfActionType.Surgery)==ESquadDecision.Suppress,"cover surgery");
Check(Order((_,m)=>m.CurrentSelfDecision=ESelfActionType.None)==ESquadDecision.None,"a mate in cover with free hands needs none");
Check(Order((_,m)=>{ m.CurrentSelfDecision=ESelfActionType.None; m.CurrentCombatDecision=ECombatDecision.Retreat; })==ESquadDecision.Suppress,"a retreat is still covered");
Check(Order((h,_)=>h.IsUnderFire=true)==ESquadDecision.None,"a helper under fire looks after himself");
Check(Order((h,_)=>h.WantsFirstAid=true)==ESquadDecision.None,"a wounded helper heals first");
Check(Order((h,_)=>h.CurrentCombatDecision=ECombatDecision.DoorTactic)==ESquadDecision.None,"a helper on a door stays on it");
Check(Order((h,_)=>h.MaySuppress=false)==ESquadDecision.None,"no order the helper cannot fire on");
Check(Order((h,_)=>h.TARGET_SUPPRESS_TOGGLE=false)==ESquadDecision.None,"suppression switched off");
Check(Order((h,_)=>h.GoalEnemy.SuppressionTarget=null)==ESquadDecision.None,"no line to the enemy");
Check(Order((h,_)=>h.AmmoRatio=.4f)==ESquadDecision.None,"too few rounds");
Check(Order((_,m)=>{ m.HasEarPiece=true; m.Position=new(31); })==ESquadDecision.None
    && Order((h,m)=>{ h.HasEarPiece=true; m.Position=new(31); })==ESquadDecision.None
    && Order((h,m)=>{ h.HasEarPiece=true; m.Position=new(29); })==ESquadDecision.Suppress,"only a mate close by");

// An enemy that was only heard was not seen recently, so the squad can act on it
void OnlyHeard(BotComponent h,BotComponent m)
{
    h.GoalEnemy.Seen=false; h.GoalEnemy.TimeSinceSeen=-1;
    m.CurrentSelfDecision=ESelfActionType.None; m.CurrentCombatDecision=ECombatDecision.Search;
}
Check(Order(OnlyHeard)==ESquadDecision.GroupSearch,"join the search for an enemy that was only heard");
Check(Order((h,m)=>{ OnlyHeard(h,m); h.GoalEnemy.Seen=true; h.GoalEnemy.TimeSinceSeen=9; })==ESquadDecision.None,"a recent sighting keeps the bot on its own plan");
Check(Order((h,m)=>{ OnlyHeard(h,m); h.CurrentCombatDecision=ECombatDecision.DoorTactic; })==ESquadDecision.None,"a door tactic on that enemy is not broken off");
Console.WriteLine($"{checks} squad priority, cached assault, roster, authority and personality checks passed.");
