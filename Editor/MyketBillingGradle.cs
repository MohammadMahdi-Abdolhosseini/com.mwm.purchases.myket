#if UNITY_ANDROID
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Android;

namespace Mwm.Purchases.Myket
{
    internal sealed class MyketBillingGradle : IPostGenerateGradleAndroidProject
    {
        public int callbackOrder => 110;

        private static void AddGoogleMirror(string settingsPath)
        {
            const string mirror = "https://maven.aliyun.com/repository/google";
            string settings = File.ReadAllText(settingsPath);
            if (settings.Contains(mirror))
                return;

            string repository = $"maven {{ url '{mirror}' }}";
            string updated = System.Text.RegularExpressions.Regex.Replace(settings, @"(?m)^([ \t]*)google\(\)[ \t]*\r?$",
                match => match.Groups[1].Value + repository + "\n" + match.Value);
            if (updated == settings)
                updated += "\ndependencyResolutionManagement { repositories { " + repository + " } }\n";
            File.WriteAllText(settingsPath, updated);
        }

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string store = Environment.GetEnvironmentVariable("MWM_ANDROID_STORE");
            var defines = PlayerSettings.GetScriptingDefineSymbols(UnityEditor.Build.NamedBuildTarget.Android);
            bool myket = store == null ? defines.Split(';').Contains("STORE_MYKET") : store == "myket";
            if (!myket)
                return;
            AddGoogleMirror(Path.Combine(path, "..", "settings.gradle"));
            AppendOnce(Path.Combine(path, "build.gradle"),
                "dependencies { implementation 'ir.myket:billing-unity:2.2' }");
            AppendOnce(Path.Combine(path, "..", "settings.gradle"),
                "dependencyResolutionManagement { repositories { maven { url 'https://maven.myket.ir' } } }");
            AppendOnce(Path.Combine(path, "..", "launcher", "build.gradle"),
                "android.defaultConfig.manifestPlaceholders.putAll([marketApplicationId: 'ir.mservices.market', marketBindAddress: 'ir.mservices.market.InAppBillingService.BIND', marketPermission: 'ir.mservices.market.BILLING'])");
            AppendOnce(Path.Combine(path, "proguard-unity.txt"),
                "-keep class ir.myket.billingclient.** { *; }\n-keep interface ir.myket.billingclient.** { *; }\n-keep class com.android.vending.billing.** { *; }\n-keep interface com.android.vending.billing.** { *; }");
        }

        private static void AppendOnce(string path, string text)
        {
            if (!File.Exists(path) || !File.ReadAllText(path).Contains(text))
                File.AppendAllText(path, "\n" + text + "\n");
        }
    }
}
#endif
