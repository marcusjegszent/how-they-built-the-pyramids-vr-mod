// Startet Unitys OpenXR-Anbieter in einem Spiel, das ohne XR-Einstellungen gebaut wurde.
// Vorgehen nach gwyf-vr (DrDraxi, MIT) und PeakXR (ThePhaseless, MIT), siehe LICENSES.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;
using UnityEngine.XR.OpenXR.Features.Interactions;

namespace PyramidVR
{
    internal static class OpenXRBootstrap
    {
        private static XRGeneralSettings _general;
        private static XRManagerSettings _manager;
        private static OpenXRLoader _loader;
        private static OpenXRSettings _settings;

        public static bool Start()
        {
            var descriptors = new List<ISubsystemDescriptor>();
            SubsystemManager.GetAllSubsystemDescriptors(descriptors);
            Plugin.Log.LogInfo($"Subsysteme: {string.Join(", ", descriptors.Select(d => d.id))}; Grafik: {SystemInfo.graphicsDeviceType}");
            if (!descriptors.Any(d => d.id == "OpenXR Display") || !descriptors.Any(d => d.id == "OpenXR Input"))
            {
                Plugin.Log.LogError("OpenXR ist nicht registriert. Fehlt Pyramid_Data/UnitySubsystems/UnityOpenXR oder Plugins/x86_64/UnityOpenXR.dll?");
                return false;
            }

            _general = Keep(ScriptableObject.CreateInstance<XRGeneralSettings>());
            _manager = Keep(ScriptableObject.CreateInstance<XRManagerSettings>());
            _settings = Keep(ScriptableObject.CreateInstance<OpenXRSettings>());
            _loader = Keep(ScriptableObject.CreateInstance<OpenXRLoader>());

            _general.Manager = _manager;
            _manager.automaticLoading = false;
            _manager.automaticRunning = false;
            ((List<XRLoader>)_manager.activeLoaders).Add(_loader);

            // MultiPass: jedes Auge einzeln. Langsamer, braucht aber keine Stereo-Varianten der Spiel-Shader.
            _settings.renderMode = OpenXRSettings.RenderMode.MultiPass;
            _settings.depthSubmissionMode = OpenXRSettings.DepthSubmissionMode.None;
            Set(typeof(OpenXRSettings), _settings, "features", new OpenXRFeature[]
            {
                Profile<OculusTouchControllerProfile>("Oculus Touch Controller Profile", OculusTouchControllerProfile.featureId),
                Profile<MetaQuestTouchPlusControllerProfile>("Meta Quest Touch Plus Controller Profile", MetaQuestTouchPlusControllerProfile.featureId, "XR_META_touch_controller_plus"),
                Profile<MetaQuestTouchProControllerProfile>("Meta Quest Touch Pro Controller Profile", MetaQuestTouchProControllerProfile.featureId, "XR_FB_touch_controller_pro"),
                Profile<ValveIndexControllerProfile>("Valve Index Controller Profile", ValveIndexControllerProfile.featureId),
                Profile<KHRSimpleControllerProfile>("Khronos Simple Controller Profile", KHRSimpleControllerProfile.featureId),
            });

            _manager.InitializeLoaderSync();
            if (_manager.activeLoader == null)
            {
                Plugin.Log.LogError("OpenXR-Loader konnte nicht starten.");
                LogReport();
                return false;
            }

            _manager.StartSubsystems();
            var displays = new List<XRDisplaySubsystem>();
            SubsystemManager.GetSubsystems(displays);
            if (displays.Count == 0)
            {
                Plugin.Log.LogError("OpenXR lief an, aber es gibt keine Headset-Anzeige.");
                LogReport();
                _manager.DeinitializeLoader();
                return false;
            }

            OpenXRRuntime.wantsToQuit += () => false;
            Plugin.Log.LogInfo($"OpenXR laeuft: {OpenXRRuntime.name} {OpenXRRuntime.version}");
            return true;
        }

        [DllImport("UnityOpenXR", EntryPoint = "DiagnosticReport_GenerateReport")]
        private static extern IntPtr GenerateReport();

        [DllImport("UnityOpenXR", EntryPoint = "DiagnosticReport_ReleaseReport")]
        private static extern void ReleaseReport(IntPtr report);

        private static void LogReport()
        {
            try
            {
                var p = GenerateReport();
                if (p == IntPtr.Zero) return;
                Plugin.Log.LogWarning("OpenXR-Bericht:\n" + Marshal.PtrToStringAnsi(p));
                ReleaseReport(p);
            }
            catch (Exception e) { Plugin.Log.LogWarning("OpenXR-Bericht nicht lesbar: " + e.Message); }
        }

        private static T Keep<T>(T o) where T : UnityEngine.Object
        {
            o.hideFlags = HideFlags.HideAndDontSave;
            return o;
        }

        private static OpenXRFeature Profile<T>(string name, string id, string ext = "") where T : OpenXRFeature
        {
            var f = Keep(ScriptableObject.CreateInstance<T>());
            var t = typeof(OpenXRFeature);
            Set(t, f, "nameUi", name);
            Set(t, f, "version", "0.0.1");
            Set(t, f, "featureIdInternal", id);
            Set(t, f, "openxrExtensionStrings", ext);
            Set(t, f, "company", "Unity");
            Set(t, f, "priority", 0);
            Set(t, f, "required", false);
            f.enabled = true;
            return f;
        }

        private static void Set(Type t, object target, string field, object value)
        {
            var f = t.GetField(field, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (f == null) throw new MissingFieldException(t.Name, field);
            f.SetValue(target, value);
        }
    }
}
