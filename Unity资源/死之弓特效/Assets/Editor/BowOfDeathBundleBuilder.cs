using UnityEditor;

//按工程保存的 RimUnity 配置导出 1.7 明文资源。
public static class BowOfDeathBundleBuilder
{
    [MenuItem("死之弓/导出 1.7 RimUnity 明文资源")]
    public static void BuildAndDeploy()
    {
        RimUnity.Editor.RimUnityWorkflow.ExportAll();
    }
}