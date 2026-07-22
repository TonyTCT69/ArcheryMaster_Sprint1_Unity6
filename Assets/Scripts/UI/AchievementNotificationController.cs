using System.Collections.Generic;
using UnityEngine;

public sealed class AchievementNotificationController : MonoBehaviour
{
    private readonly Queue<RuntimeAchievementDefinition> queue=new Queue<RuntimeAchievementDefinition>();
    private RuntimeAchievementDefinition current; private float until;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Ensure(){if(FindFirstObjectByType<AchievementNotificationController>()==null){GameObject go=new GameObject("AchievementNotifications");DontDestroyOnLoad(go);go.AddComponent<AchievementNotificationController>();}}
    private void OnEnable(){AchievementEvents.Completed+=Enqueue;}
    private void OnDisable(){AchievementEvents.Completed-=Enqueue;}
    private void Enqueue(RuntimeAchievementDefinition value){if(value!=null)queue.Enqueue(value);if(current==null)ShowNext();}
    private void Update(){if(current!=null&&Time.unscaledTime>=until)ShowNext();}
    private void ShowNext(){current=queue.Count>0?queue.Dequeue():null;until=Time.unscaledTime+3f;if(current!=null&&AudioManager.Instance!=null)AudioManager.Instance.PlayHit();}
    private void OnGUI(){if(current==null)return;float w=Mathf.Min(560f,Screen.width*0.42f);Rect r=new Rect((Screen.width-w)*0.5f,Screen.safeArea.yMin+24f,w,92f);GUI.color=new Color(0.12f,0.055f,0.015f,0.94f);GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=Color.white;GUIStyle s=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontSize=Mathf.Max(16,Mathf.RoundToInt(Screen.height*0.022f)),fontStyle=FontStyle.Bold};s.normal.textColor=new Color(1f,0.8f,0.2f);string reward=current.Rewards.Length>0?current.Rewards[0].displayName:"";GUI.Label(r,"SUCCÈS DÉBLOQUÉ !\n"+current.Name+"\nRécompense : "+reward,s);}
}
