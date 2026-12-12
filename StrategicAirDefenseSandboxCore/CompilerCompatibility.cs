// netstandard2.1 没有 C# 9/11 记录与 required 成员所需的元数据标记。
// 这些仅是编译器标记，不改变原仿真模型的运行逻辑。
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Assembly-CSharp")]

namespace System.Runtime.CompilerServices
{
    internal sealed class IsExternalInit { }

    [System.AttributeUsage(System.AttributeTargets.All, Inherited = false)]
    internal sealed class RequiredMemberAttribute : System.Attribute { }

    [System.AttributeUsage(System.AttributeTargets.All, Inherited = false)]
    internal sealed class CompilerFeatureRequiredAttribute : System.Attribute
    {
        public CompilerFeatureRequiredAttribute(string featureName) { }
        public bool IsOptional { get; set; }
    }
}
