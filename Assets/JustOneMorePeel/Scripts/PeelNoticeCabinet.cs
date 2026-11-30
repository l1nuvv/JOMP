using System.Collections.Generic;
using UnityEngine;

namespace JustOneMorePeel
{
    internal sealed class PeelNoticeCabinet
    {
        readonly Collider cabinet;
        readonly TextMesh sign;
        internal bool RouteAreas { get; }
        internal PeelNoticeCollection Collection { get; private set; }

        internal PeelNoticeCabinet(Collider cabinet, TextMesh sign, bool routeAreas)
        {
            this.cabinet = cabinet;
            this.sign = sign;
            RouteAreas = routeAreas;
        }

        internal void Restore(PeelSettings settings, IReadOnlyList<PeelPosterStack> stacks)
        {
            Collection = new PeelNoticeCollection(settings, stacks, RouteAreas);
            Collection.Restore(stacks);
        }

        internal bool CanRead(Camera view) =>
            Physics.Raycast(view.transform.position, view.transform.forward, out var hit, 2.2f) &&
            MatchesHit(hit);

        internal bool MatchesHit(RaycastHit hit) => hit.distance <= 2.2f && hit.collider == cabinet;

        internal static string Title(bool ru) => ru ? "Объявления нашего двора" : "Our courtyard notices";

        internal void ApplyLanguage(PeelSettings settings)
        {
            if (sign) sign.text = settings.Language == PeelLanguage.Russian
                ? "Объявления\nнашего двора" : "Our courtyard\nnotices";
        }
    }
}
