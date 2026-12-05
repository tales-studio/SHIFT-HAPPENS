using System;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace ShiftHappens.Cutscenes
{
    [Serializable]
    public sealed class VideoSurface
    {
        [SerializeField] private GameObject screen;
        [SerializeField] private RawImage display;
        [SerializeField] private AspectRatioFitter fitter;

        private RenderTexture texture;

        public RenderTexture Show(int videoWidth, int videoHeight)
        {
            ReleaseTexture();

            int width = Mathf.Max(1, videoWidth);
            int height = Mathf.Max(1, videoHeight);

            texture = new RenderTexture(width, height, 0);
            display.texture = texture;
            fitter.aspectRatio = (float)width / height;
            screen.SetActive(true);
            return texture;
        }

        public void Hide()
        {
            screen.SetActive(false);
            display.texture = null;
            ReleaseTexture();
        }

        private void ReleaseTexture()
        {
            if (texture == null) return;

            texture.Release();
            Object.Destroy(texture);
            texture = null;
        }
    }
}
