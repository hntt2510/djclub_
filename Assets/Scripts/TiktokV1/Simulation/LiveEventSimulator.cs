using UnityEngine;
using TikTokV1.Core;

namespace TikTokV1.Simulation
{
    public class LiveEventSimulator : MonoBehaviour
    {
        private string userId = "sim_001";
        private string userName = "ThanhTam";

        private void OnGUI()
        {
            GUILayout.BeginArea(
                new Rect(20, 250, 300, 300),
                GUI.skin.box
            );

            GUILayout.Label("TikTok LIVE Simulator");

            GUILayout.Label("User ID");
            userId = GUILayout.TextField(userId);

            GUILayout.Label("Username");
            userName = GUILayout.TextField(userName);

            GUILayout.Space(10);

            if (GUILayout.Button("HEY", GUILayout.Height(40)))
            {
                SendHey();
            }

            GUILayout.EndArea();
        }

        private void SendHey()
        {
            var liveEvent = new LiveEvent
            {
                Type = LiveEventType.Comment,
                UserId = userId,
                UserName = userName,
                Message = "hey"
            };

            LiveEventManager.Instance.Publish(liveEvent);
        }
    }
}