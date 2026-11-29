using UnityEditor;
using UnityEngine;

namespace Mwm.Purchases.Myket
{
    [CustomEditor(typeof(MyketPaymentProvider))]
    internal sealed class MyketPaymentProviderEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            var provider = (MyketPaymentProvider)target;
            EditorGUILayout.HelpBox(provider.IsConnected ? "Connected to Myket." :
                "The game creates this receiver with its Myket billing public key.", MessageType.Info);
        }
    }
}
