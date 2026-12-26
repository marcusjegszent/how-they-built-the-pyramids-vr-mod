using System;
using System.IO;
using Pyramid.Player;
using UnityEngine;

namespace PyramidVR
{
    /// <summary>
    /// T3nT4ra, das Maskottchen von VRgamingworld, begruesst im Hauptmenue. Sie liegt hinter allen
    /// Menuefenstern, nimmt keine Klicks an und verschwindet, sobald eine Welt geladen ist.
    /// </summary>
    internal sealed class VRMascot : MonoBehaviour
    {
        private Transform _quad;

        private void Start()
        {
            try
            {
                using var s = typeof(VRMascot).Assembly.GetManifestResourceStream("t3nt4ra.png");
                using var m = new MemoryStream();
                s.CopyTo(m);
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, true);
                if (!tex.LoadImage(m.ToArray(), true)) throw new InvalidDataException("t3nt4ra.png");
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.filterMode = FilterMode.Trilinear;
                tex.anisoLevel = 4;

                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                q.name = "T3nT4ra";
                Destroy(q.GetComponent<Collider>());
                q.GetComponent<MeshFilter>().mesh.colors = new[] { Color.white, Color.white, Color.white, Color.white };
                var mat = VRScreen.I.Overlay(Color.white, 4490); // vor der Welt, hinter dem VR-Bildschirm (4500)
                mat.mainTexture = tex;
                var mr = q.GetComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
                q.SetActive(false);
                _quad = q.transform;
                _quad.SetParent(transform, false);
            }
            catch (Exception e)
            {
                // Nur Schmuck: ohne Bild laeuft die Mod normal weiter.
                Plugin.Log.LogWarning($"Maskottchen nicht geladen: {e.Message}");
                enabled = false;
            }
        }

        /// <summary>Wird von VRScreen aufgerufen, sobald der Bildschirm fuer dieses Bild steht.</summary>
        internal void Place(Transform screen)
        {
            if (_quad == null) return;
            var show = Plugin.Mascot.Value && VRRig.I != null && !VRRig.I.Playing && PlayerSetup.Local == null;
            if (_quad.gameObject.activeSelf != show) _quad.gameObject.SetActive(show);
            if (!show) return;
            // Freie Flaeche: rechts vom Menue, links der Neuigkeiten, ueber der Weltkarte.
            var h = screen.localScale.y;
            var t = Time.unscaledTime;
            _quad.SetPositionAndRotation(
                screen.TransformPoint(new Vector3(0.066f, -0.08f, 0f)) + screen.up * (h * 0.008f * Mathf.Sin(t * 1.6f)),
                screen.rotation * Quaternion.Euler(0f, 0f, 1.5f * Mathf.Sin(t * 1.1f)));
            _quad.localScale = new Vector3(h * 0.4f, h * 0.4f, 1f);
        }
    }
}
