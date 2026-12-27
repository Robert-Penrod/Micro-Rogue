using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.IO;
[InitializeOnLoad]
static class GymSnapTemp {
 const string folder=@"C:\Users\rober\OneDrive\Documents\ChatGPT\Micro Rogue\";
 const string key="GymSnap40836";
 static double start;
 static int count;
 static GymSnapTemp(){EditorApplication.delayCall+=Init;}
 static void Log(string s)=>File.AppendAllText(folder+"gym-log.txt",s+"\n");
 static void Init(){
 if(SessionState.GetBool(key,false)){
 EditorApplication.playModeStateChanged+=State;
 start=EditorApplication.timeSinceStartup;
 EditorApplication.update+=Tick;return;}
 if(File.Exists(folder+"gym-log.txt")||EditorApplication.isPlayingOrWillChangePlaymode)return;
 for(int i=0;i<EditorSceneManager.sceneCount;i++)if(EditorSceneManager.GetSceneAt(i).isDirty){Log("dirty");return;}
 Log("starting");
 SessionState.SetString(key+"old",AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
 SessionState.SetBool(key,true);
 EditorApplication.playModeStateChanged+=State;
 EditorSceneManager.playModeStartScene=AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/Test/Gym.unity");
 EditorApplication.EnterPlaymode();
 }
 static void State(PlayModeStateChange s){
 if(s==PlayModeStateChange.EnteredPlayMode){start=EditorApplication.timeSinceStartup;EditorApplication.update-=Tick;EditorApplication.update+=Tick;Log("playing");}
 if(s==PlayModeStateChange.EnteredEditMode){
 var path=SessionState.GetString(key+"old","");
 EditorSceneManager.playModeStartScene=path==""?null:AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
 SessionState.SetBool(key,false);EditorApplication.update-=Tick;Log("restored");}}
 static void Tick(){
 if(!EditorApplication.isPlaying||!Application.isPlaying)return;
 if(EditorApplication.timeSinceStartup-start>24||count>=4&&File.Exists(folder+"Flight3.png")){EditorApplication.update-=Tick;EditorApplication.ExitPlaymode();return;}
 if(Time.frameCount<10||count>=4)return;
 var p=Object.FindFirstObjectByType<Player>();
 if(!p||!p.Actor)return;
 var sys=p.Actor.SkillSystem;
 var skill=Resources.Load<Skill>("Skill/Base/Boomerang");
 if(skill&&!sys.HasSkill(skill)){Log("equipping");sys.AddSkill(skill);}
 foreach(var b in Object.FindObjectsByType<SIE_Boomerang>(FindObjectsSortMode.None)){
 var i=b.GetComponent<SkillInstance>();
 if(!i.Skill||i.Skill.Actor!=p.Actor||i.State!=SkillInstance.SkillInstanceState.Activated)continue;
 float d=Vector2.Distance(b.transform.position,p.Actor.transform.position);
 if(d<1.3f+count*.45f)continue;
 Log("flight "+d);ScreenCapture.CaptureScreenshot(folder+"Flight"+count+++".png",2);break;
 }}}
