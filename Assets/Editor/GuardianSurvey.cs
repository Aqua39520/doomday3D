using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class GuardianSurvey
{
    public static void Inspect()
    {
        if (!Application.isBatchMode) return;
        for (int i = 1; i <= 3; i++)
        {
            var scene = EditorSceneManager.OpenScene($"Assets/Scenes/Level{i:00}_Laboratory.unity");
            Debug.Log("SCAN " + scene.name);
            foreach (var root in scene.GetRootGameObjects())
            {
                var t = root.transform;
                Debug.Log($"SCAN {root.name} active={root.activeSelf} p={t.position} r={t.eulerAngles} size={t.lossyScale} " +
                          string.Join(",", root.GetComponents<Component>().Select(c => c ? c.GetType().Name : "MISSING")));
                if (root.name == "Laboratory_Environment" || root.name.Contains("ExitPortal"))
                {
                    foreach (var c in root.GetComponentsInChildren<Collider>())
                        Debug.Log($"VOL {c.name} trig={c.isTrigger} {c.bounds}");
                    foreach (var r in root.GetComponentsInChildren<MeshRenderer>())
                        if (i != 1 || System.Text.RegularExpressions.Regex.IsMatch(r.name, "Table|Floor|Wall|Tank|Cabinet|Ceiling|Liquid"))
                            Debug.Log($"MESH {r.name} {r.bounds} {r.sharedMaterial?.name}");
                }
                else foreach (var r in root.GetComponentsInChildren<SkinnedMeshRenderer>().Take(4))
                    Debug.Log($"SKIN {r.name} {r.bounds} {r.sharedMaterial?.shader.name}");
            }
        }
    }
}
