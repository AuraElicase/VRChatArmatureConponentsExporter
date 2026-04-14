using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEditor;
using UnityEngine;
using VRC.SDK3.Dynamics.PhysBone.Components;

public class VRCArmatureComponentsExporter
{
    private static GameObject originalArmature;
    private static GameObject phyboneObject;

    [MenuItem("GameObject/导出所有VRChat组件", true, 1)]
    static bool ExportAllVRChatComponentsValidate()
    {
        if (Selection.activeObject != null && Selection.activeObject.name.StartsWith("Armature", System.StringComparison.OrdinalIgnoreCase))
        {
            return true;
        } else
        {
            return false;
        }
    }

    [MenuItem("GameObject/导出所有VRChat组件", false, 1)]
    static void ExportAllVRChatComponents()
    {
        originalArmature = Selection.activeGameObject;

        if (originalArmature == null)
        {
            Debug.LogError("请先选中一个 Armature 对象！");
            return;
        }

        // 复制动骨到PB
        CopyArmatureToPB();
        // 同步Root Transform到原骨骼
        LinkRootTransformToBone();
        // 同步原来的Ignore Transforms(todo，遇到了再说)
        // 删除原来骨骼的动骨数据
        RemoveVRCComponentsRecursively(originalArmature);
    }

    // 将动骨结构复制到PB Object
    private static void CopyArmatureToPB()
    {
        phyboneObject = Object.Instantiate(originalArmature, originalArmature.transform.parent);
        phyboneObject.name = "PB";
        phyboneObject.transform.localPosition = originalArmature.transform.localPosition;
        phyboneObject.transform.localRotation = originalArmature.transform.localRotation;
        phyboneObject.transform.localScale = originalArmature.transform.localScale;
    }

    // 同步Root Transform
    static void LinkRootTransformToBone()
    {
        if (phyboneObject == null || originalArmature == null)
            return;

        // 先构建骨骼字典（name -> Transform）
        Dictionary<string, Transform> boneMap = new Dictionary<string, Transform>();
        BuildBoneMap(originalArmature.transform, boneMap);

        // 递归处理 phyboneObject
        ProcessPhyboneRecursive(phyboneObject.transform, boneMap);
    }

    // 构建骨骼索引（递归）
    static void BuildBoneMap(Transform root, Dictionary<string, Transform> map)
    {
        foreach (Transform child in root)
        {
            if (!map.ContainsKey(child.name))
                map.Add(child.name, child);

            BuildBoneMap(child, map);
        }
    }

    // 递归处理 phybone
    static void ProcessPhyboneRecursive(Transform pb, Dictionary<string, Transform> boneMap)
    {
        Component vrcpb = pb.GetComponent<VRCPhysBone>();
        Component vrcpbc = pb.GetComponent<VRCPhysBoneCollider>();

        if (vrcpb != null && boneMap.TryGetValue(pb.name, out Transform bone))
        {
            SerializedObject so = new SerializedObject(vrcpb);
            SerializedProperty prop = so.FindProperty("rootTransform");
            prop.objectReferenceValue = bone;
            so.ApplyModifiedProperties();
        }

        if (vrcpbc != null && boneMap.TryGetValue(pb.name, out bone))
        {
            SerializedObject so2 = new SerializedObject(vrcpbc);
            SerializedProperty prop2 = so2.FindProperty("rootTransform");
            prop2.objectReferenceValue = bone;
            so2.ApplyModifiedProperties();
        }

        // 递归子节点
        foreach (Transform child in pb)
        {
            ProcessPhyboneRecursive(child, boneMap);
        }
    }

    // 清理原骨骼的VRC脚本数据
    static void RemoveVRCComponentsRecursively(GameObject obj)
    {
        var components = obj.GetComponents<Component>();

        foreach (var comp in components)
        {
            if (comp == null) continue;
            if (comp is Transform) continue;

            if (comp.GetType().Name.Contains("VRC"))
            {
                Object.DestroyImmediate(comp, true);
            }
        }

        foreach (Transform child in obj.transform)
        {
            RemoveVRCComponentsRecursively(child.gameObject);
        }
    }
}
