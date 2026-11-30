#if UNITY_ANDROID
using System;
using System.IO;
using System.Xml;
using UnityEditor.Android;
using UnityEngine;

namespace PipHop.EditorTools
{
    /// <summary>
    /// Touches the generated AndroidManifest.xml: marks the app as a game (Android 16 ignores the portrait
    /// lock on tablets and foldables for everything except games) and declares the portrait-screen feature
    /// optional, so Google Play does not hide the game from devices without it.
    /// </summary>
    public sealed class PipHopAndroidPostprocess : IPostGenerateGradleAndroidProject
    {
        private const string AndroidNs = "http://schemas.android.com/apk/res/android", PortraitFeature = "android.hardware.screen.portrait";

        public int callbackOrder { get { return 900; } }

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string manifest = Path.Combine(path, "src", "main", "AndroidManifest.xml");
            try
            {
                if (!File.Exists(manifest)) { Debug.LogWarning("PipHop: AndroidManifest.xml not found at " + manifest); return; }
                XmlDocument doc = new XmlDocument();
                doc.Load(manifest);
                XmlElement app = doc.SelectSingleNode("/manifest/application") as XmlElement;
                if (app == null) return;
                if (string.IsNullOrEmpty(app.GetAttribute("appCategory", AndroidNs))) SetAttribute(doc, app, "appCategory", "game");
                XmlElement feature = null;
                foreach (XmlNode node in doc.DocumentElement.ChildNodes)
                {
                    XmlElement element = node as XmlElement;
                    if (element != null && element.Name == "uses-feature" && element.GetAttribute("name", AndroidNs) == PortraitFeature) feature = element;
                }
                if (feature == null)
                {
                    feature = doc.CreateElement("uses-feature");
                    doc.DocumentElement.InsertBefore(feature, app);
                    SetAttribute(doc, feature, "name", PortraitFeature);
                }
                SetAttribute(doc, feature, "required", "false");
                doc.Save(manifest);
            }
            catch (Exception e)
            {
                // Never break the build over this: the game works without these marks.
                Debug.LogWarning("PipHop: AndroidManifest.xml was not adjusted: " + e.Message);
            }
        }

        private static void SetAttribute(XmlDocument doc, XmlElement element, string local, string value)
        {
            XmlAttribute attribute = element.GetAttributeNode(local, AndroidNs);
            if (attribute == null)
            {
                attribute = doc.CreateAttribute("android", local, AndroidNs);
                element.Attributes.Append(attribute);
            }
            attribute.Value = value;
        }
    }
}
#endif
