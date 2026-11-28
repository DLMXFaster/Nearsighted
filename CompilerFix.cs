using System.Runtime.InteropServices;

// 这个文件是为了解决 Visual Studio 编译时产生的 CS1759 互操作类型报错
// 通过自定义一个同名特性，骗过编译器，让其认为底层的互操作类型已经被处理过
namespace System.Runtime.InteropServices
{
    [AttributeUsage(AttributeTargets.Assembly, Inherited = false)]
    public sealed class PrimaryInteropAssemblyAttribute : Attribute
    {
        public PrimaryInteropAssemblyAttribute(int major, int minor) { }
    }
}