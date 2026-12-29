using Bai25.Interaction;
using Bai25.VR;
using UnityEngine;

namespace Bai25.Player
{
    // Choose one input stack before QuestVRRig.Awake can reparent the shared camera.
    [DefaultExecutionOrder(-300)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(FirstPersonController), typeof(PlayerInteractor))]
    [RequireComponent(typeof(QuestVRRig), typeof(QuestHandRayInteractor))]
    public sealed class LabPlatform : MonoBehaviour
    {
        [SerializeField] private QuestWorldHudAdapter worldHud;

        public LabInteractor ActiveInteractor { get; private set; }

        public void Configure(QuestWorldHudAdapter adapter) => worldHud = adapter;

#if UNITY_EDITOR
        public static bool SimulateQuest
        {
            get => UnityEditor.SessionState.GetBool("Bai25.SimulateQuest", false);
            set => UnityEditor.SessionState.SetBool("Bai25.SimulateQuest", value);
        }
#endif

        private static bool UseQuestControls()
        {
#if UNITY_EDITOR
            return SimulateQuest || QuestVRRig.HasRunningDisplay();
#elif UNITY_WEBGL
            return false;
#elif UNITY_ANDROID || BAI25_QUEST_SIMULATOR
            return true;
#else
            return QuestVRRig.HasRunningDisplay();
#endif
        }

        private void Awake()
        {
            bool quest = UseQuestControls();
            var desktop = GetComponent<PlayerInteractor>();
            var hands = GetComponent<QuestHandRayInteractor>();
            ActiveInteractor = quest ? hands : desktop;
            GetComponent<FirstPersonController>().enabled = desktop.enabled = !quest;
            GetComponent<QuestVRRig>().enabled = hands.enabled = quest;
            worldHud.enabled = quest;
        }
    }
}
