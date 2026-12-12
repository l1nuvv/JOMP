using System.Collections;
using UnityEngine;

namespace JustOneMorePeel
{
    public sealed class PeelPavilion : MonoBehaviour
    {
        [SerializeField] private bool concertShift;
        [SerializeField] private Collider lightSwitch;
        [SerializeField] private GameObject backlight;
        [SerializeField] private TextMesh pavilionSign;
        [SerializeField] private TextMesh workOrder;

        [Header("Concert shift")]
        [SerializeField] private PeelPosterStack railNotice;
        [SerializeField] private Collider serviceDoor;
        [SerializeField] private Transform doorHinge;
        [SerializeField] private Transform returnShutter;
        [SerializeField] private PeelPosterStack handleNotice;
        [SerializeField] private PeelPosterStack[] platformNotices;
        [SerializeField] private PeelPosterStack reverseNotices;

        const float DoorReach = 2.5f;
        const float ShutterTravel = 2.56f;
        Vector3 shutterClosed;
        internal string SaveId => concertShift ? PeelWorldSave.PavilionConcertScene : PeelWorldSave.PavilionScene;
        internal bool IsLit => backlight.activeSelf;
        internal bool DoorOpen { get; private set; }
        internal bool HasFoldBehindRail(PeelPosterStack stack) => stack == railNotice && stack.CurrentStrips[3].IsExposed;

        void Awake()
        {
            if (!concertShift) return;
            shutterClosed = returnShutter.localPosition;
            GetComponent<PeelGame>().PosterWasCleared += OnPosterCleared;
        }

        void OnPosterCleared(PeelPosterStack stack)
        {
            if (stack == reverseNotices && stack.RemainingPosters == 0)
                StartCoroutine(OpenPassage(SetShutter, .7f));
        }

        internal bool MatchesDoorHit(RaycastHit hit) =>
            concertShift && !DoorOpen && handleNotice.RemainingPosters == 0 &&
            hit.distance <= DoorReach && hit.collider == serviceDoor;

        internal bool TryOpenDoor(Camera view)
        {
            if (!concertShift || DoorOpen ||
                !Physics.Raycast(view.transform.position, view.transform.forward, out var hit, DoorReach) ||
                !MatchesDoorHit(hit)) return false;
            DoorOpen = true;
            StartCoroutine(OpenPassage(SetDoor, .45f));
            return true;
        }

        static IEnumerator OpenPassage(System.Action<float> move, float duration)
        {
            for (float elapsed = 0; elapsed < duration; elapsed += Time.deltaTime)
            {
                move(Mathf.SmoothStep(0, 1, elapsed / duration));
                yield return null;
            }
            move(1);
        }

        void SetDoor(float fraction) => doorHinge.localRotation = Quaternion.Euler(0, -90 * fraction, 0);
        void SetShutter(float fraction) => returnShutter.localPosition = shutterClosed + Vector3.up * (ShutterTravel * fraction);

        internal void RestoreProgress(PeelWorldSave save)
        {
            SetLight(save.lightOn);
            if (!concertShift) return;
            DoorOpen = save.firstDoorOpen || save.lightOn;
            SetDoor(DoorOpen ? 1 : 0);
            SetShutter(reverseNotices.RemainingPosters == 0 ? 1 : 0);
        }

        internal string WorkObjective(int remaining, Vector3 eye, bool ru)
        {
            if (concertShift)
            {
                int upper = 0;
                foreach (var stack in platformNotices) upper += stack.RemainingPosters;
                int reverse = reverseNotices.RemainingPosters;
                if (!DoorOpen && handleNotice.RemainingPosters == 0)
                    return ru ? "Открой дверь справа" : "Open the door on the right";
                bool inside = eye.z > doorHinge.position.z;
                if (inside || remaining == handleNotice.RemainingPosters + upper + reverse)
                {
                    if (!DoorOpen) return ru ? "Освободи ручку справа" : "Uncover the handle on the right";
                    if (upper > 0) return ru ? "Сними листы над помостом" : "Peel the sheets above the platform";
                    if (reverse > 0) return ru ? "Проверь выход за витриной" : "Check the exit behind the display";
                    return ru ? "Вернись во двор" : "Return to the courtyard";
                }
            }
            return ru ? "Очисти витрину" : "Clear the display";
        }

        internal bool CanTurnOn(Camera view, int remaining) =>
            remaining == 0 && !IsLit &&
            Physics.Raycast(view.transform.position, view.transform.forward, out var hit, 2.2f) &&
            MatchesSwitchHit(hit, remaining);

        internal bool MatchesSwitchHit(RaycastHit hit, int remaining) =>
            remaining == 0 && !IsLit && hit.distance <= 2.2f && hit.collider == lightSwitch;

        internal void SetLight(bool on) => backlight.SetActive(on);

        internal void ApplyLanguage(PeelLanguage language)
        {
            bool ru = language == PeelLanguage.Russian;
            pavilionSign.text = ru ? "ДВОРОВЫЙ ПАВИЛЬОН" : "COURTYARD PAVILION";
            workOrder.text = ru ? "ЗАЯВКА №17\nОЧИСТИТЬ ВИТРИНУ" : "WORK ORDER 17\nCLEAR THE DISPLAY";
        }
    }
}
