#if UNITY_ANDROID
using System.IO;
using System.Linq;
using System.Xml.Linq;
using UnityEditor.Android;

// Native game haptics bypass Handheld.Vibrate, so declare the normal permission explicitly.
public sealed class KickManifest : IPostGenerateGradleAndroidProject {
    public int callbackOrder => 410;
    public void OnPostGenerateGradleAndroidProject(string project) {
        string file=Path.Combine(project,"src","main","AndroidManifest.xml");
        var doc=XDocument.Load(file);
        XNamespace a="http://schemas.android.com/apk/res/android";
        const string permission="android.permission.VIBRATE";
        if(doc.Root.Elements("uses-permission").Any(e=>(string)e.Attribute(a+"name")==permission))return;
        doc.Root.AddFirst(new XElement("uses-permission",new XAttribute(a+"name",permission)));
        doc.Save(file);
    }
}
#endif
