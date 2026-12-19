using UnityEngine;

namespace TarCoinRewards.Ui
{
    public class RewardChipFollower : MonoBehaviour
    {
        private const int SETTLE_FRAMES = 5;
        private const float GAP = 2f;

        public RectTransform Icon;

        private int _framesSinceShown;
        private Vector3 _lastIconPosition;

        private void OnEnable()
        {
            _framesSinceShown = 0;
        }

        private void LateUpdate()
        {
            if (Icon == null)
            {
                return;
            }

            bool settling = _framesSinceShown < SETTLE_FRAMES;
            if (settling)
            {
                _framesSinceShown++;
            }
            else if (Icon.position == _lastIconPosition)
            {
                return;
            }

            _lastIconPosition = Icon.position;
            Place();
        }

        private void Place()
        {
            RectTransform chip = (RectTransform)transform;
            Transform row = chip.parent;
            if (row == null)
            {
                return;
            }
            Vector3[] corners = new Vector3[4];
            Icon.GetWorldCorners(corners);
            Vector3 bottomLeft = row.InverseTransformPoint(corners[0]);
            Vector3 bottomRight = row.InverseTransformPoint(corners[3]);
            float middle = (bottomLeft.x + bottomRight.x) / 2f;
            chip.localPosition = new Vector3(middle, bottomLeft.y - GAP, 0f);
        }
    }
}
