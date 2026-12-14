# Exercise production controller installation and material repair.
param([switch]$Subnautica)
$ErrorActionPreference = 'Stop'
$source = Get-Content (Join-Path $PSScriptRoot '../InferiusQoL/Features/StasisRifle/StasisRifleAnimations.cs') -Raw
$source = $source.Replace('namespace InferiusQoL.Features.StasisRifle;', 'namespace InferiusQoL.Features.StasisRifle {').Replace('#endif', "}`n#endif")
$source = $source.Replace('Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location)', '"C:/StasisTest"')
$stubs = @'
using System;
using System.Reflection;
namespace HarmonyLib { public class HarmonyPatch : Attribute { public HarmonyPatch(Type t,string s){} } }
namespace UnityEngine {
 public class Texture2D {}
 public class AnimationClip { public string name; }
 public class RuntimeAnimatorController { public string name; public AnimationClip[] animationClips; }
 public class Animator { public RuntimeAnimatorController runtimeAnimatorController; public object avatar = new object(); }
 public class Material { public string name; public bool HasIllum=true; public Texture2D Texture; public bool HasProperty(string s)=>HasIllum; public void SetTexture(string s,Texture2D t){Texture=t;} }
 public class Renderer { public Material[] materials; }
 public class AssetBundle {
  public static int Loads; public static AssetBundle Source;
  public RuntimeAnimatorController Controller;
  public static AssetBundle LoadFromFile(string path){Loads++;return Source;}
  public T LoadAsset<T>(string name) where T:class => Controller as T;
 }
}
public class ArmsController {
 public UnityEngine.Animator animator = new UnityEngine.Animator();
 public T GetComponent<T>() where T:class => animator as T;
}
public class Player { public static Player main; public ArmsController armsController; }
public class PlayerTool { public virtual void OnDraw(){} }
public class StasisRifle : PlayerTool {
 public UnityEngine.Renderer[] Renderers;
 public T[] GetComponentsInChildren<T>(bool b) where T:class => Renderers as T[];
}
namespace InferiusQoL.Features.StasisRifle { internal static class StasisRifleFeature { internal static bool Registered=true; } }
namespace InferiusQoL.Assets {
 public static class IconLoader { public static UnityEngine.Texture2D Mask=new UnityEngine.Texture2D(); public static UnityEngine.Texture2D LoadTextureFromAssets(string path)=>Mask; }
}
namespace InferiusQoL.Logging {
 public enum Category { Core }
 public static class QoLLog { public static int Errors; public static void Info(Category c,string s){} public static void Error(Category c,string s,Exception e){Errors++;} }
}
public static class StasisAnimationTests {
 static int checks;
 static void Check(bool value,string message){checks++;if(!value)throw new Exception(message);}
#if BELOWZERO
 static Type Feature=>typeof(InferiusQoL.Features.StasisRifle.StasisRifleAnimations);
 static string[] Names={"stasus gun fire","stasus gun idle","stasus gun deploy","stasus gun bash","stasus gun charging","First_use_anim","stasus gun reload","Stasis_rifle_unequip"};
 static void Reset(int clipCount=8) {
  foreach(var name in new[]{"_bundle","_controller","_illumination"})Feature.GetField(name,BindingFlags.NonPublic|BindingFlags.Static).SetValue(null,null);
  Feature.GetField("_attempted",BindingFlags.NonPublic|BindingFlags.Static).SetValue(null,false);
  var clips=new UnityEngine.AnimationClip[clipCount];for(int i=0;i<clipCount;i++)clips[i]=new UnityEngine.AnimationClip{name=Names[i]};
  UnityEngine.AssetBundle.Source=new UnityEngine.AssetBundle{Controller=new UnityEngine.RuntimeAnimatorController{name="InferiusStasisRiflePlayerController",animationClips=clips}};
  UnityEngine.AssetBundle.Loads=0;InferiusQoL.Logging.QoLLog.Errors=0;
 }
 static ArmsController Arms()=>new ArmsController{animator=new UnityEngine.Animator{runtimeAnimatorController=new UnityEngine.RuntimeAnimatorController{name="player_view_female_controller"}}};
 static void Install(ArmsController a)=>Feature.GetMethod("Install",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{a});
 static void Draw(PlayerTool tool)=>Feature.GetNestedType("DrawPatch",BindingFlags.NonPublic).GetMethod("Prefix",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{tool});
#endif
 public static string Run(){
#if BELOWZERO
  Reset();var arms=Arms();var avatar=arms.animator.avatar;Install(arms);
  Check(ReferenceEquals(arms.animator.runtimeAnimatorController,UnityEngine.AssetBundle.Source.Controller),"Restored BZ controller installed");
  Check(ReferenceEquals(arms.animator.avatar,avatar),"Robin's own avatar retained with the original bone bindings");
  Install(arms);Check(UnityEngine.AssetBundle.Loads==1,"Repeated installation does not reload or replace the controller");
  var second=Arms();Install(second);Check(ReferenceEquals(second.animator.runtimeAnimatorController,arms.animator.runtimeAnimatorController),"Second save receives the restored controller");
  var body=new UnityEngine.Material{name="stasis_rifle (Instance)"};var unrelated=new UnityEngine.Material{name="battery"};var bar=new UnityEngine.Material{name="stasis_rifle_bar",HasIllum=false};
  var rifle=new StasisRifle{Renderers=new[]{new UnityEngine.Renderer{materials=new[]{body,unrelated,bar}}}};
  Player.main=new Player{armsController=arms};Draw(rifle);
  Check(ReferenceEquals(body.Texture,InferiusQoL.Assets.IconLoader.Mask),"Restore missing illumination mask on rifle body");
  Check(unrelated.Texture==null && bar.Texture==null,"Other materials remain untouched");
  Draw(new PlayerTool());Check(UnityEngine.AssetBundle.Loads==1,"Other tools do not trigger asset loading");
  Reset(7);arms=Arms();var before=arms.animator.runtimeAnimatorController;Install(arms);
  Check(ReferenceEquals(before,arms.animator.runtimeAnimatorController) && InferiusQoL.Logging.QoLLog.Errors==1,"Incomplete assets never replace the working player controller");
  Install(arms);Check(UnityEngine.AssetBundle.Loads==1,"Broken bundle is not retried every frame");
  Reset();UnityEngine.AssetBundle.Source=null;arms=Arms();before=arms.animator.runtimeAnimatorController;Install(arms);
  Check(ReferenceEquals(before,arms.animator.runtimeAnimatorController) && InferiusQoL.Logging.QoLLog.Errors==1,"Missing bundle preserves the native controller");
  Reset();Install(null);arms=Arms();arms.animator=null;Install(arms);Check(UnityEngine.AssetBundle.Loads==0,"Missing player/animator during teardown is safe");
  arms=Arms();arms.animator.runtimeAnimatorController=null;Install(arms);Check(UnityEngine.AssetBundle.Loads==0,"Uninitialized controller is safe");
#else
  Check(typeof(StasisAnimationTests).Assembly.GetType("InferiusQoL.Features.StasisRifle.StasisRifleAnimations")==null,"SN1 animations remain native");
#endif
  return checks+" original stasis animation integration checks passed";
 }
}
'@
$target=if($Subnautica){'SUBNAUTICA'}else{'BELOWZERO'}
Add-Type -TypeDefinition ($stubs+"`n"+$source) -CompilerOptions @("/define:$target",'/nullable:annotations')
[StasisAnimationTests]::Run()
