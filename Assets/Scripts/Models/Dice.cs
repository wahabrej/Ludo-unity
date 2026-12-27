using UnityEngine;

namespace LudoTournament.Models
{
    public class Dice : MonoBehaviour
    {
        public SpriteRenderer faceRenderer;
        public Sprite[] faces;
        public int currentValue;

        public void SetValue(int value)
        {
            currentValue = value;
            if (faceRenderer != null && faces != null && value >= 1 && value <= 6 && faces.Length >= value)
            {
                faceRenderer.sprite = faces[value - 1];
            }
        }

        public void Hide()
        {
            if (faceRenderer != null) faceRenderer.sprite = null;
        }
    }
}
