// The platform's natvis file (Documents/architecture/native-debug-info-v1-draft.md, section 5.8, part 5): how Visual Studio shows the
// kernel's kinds, which NativeCompiler.LLVM's Debug.cs describes as structs of their layouts under these names. A link with debug
// information writes it beside its import libraries and gives it to lld-link (/natvis:), which puts it in the PDB, where Visual Studio
// finds it whenever it loads the PDB.
namespace NativeCompiler.Linker;

static class Natvis
{
    /// <summary>The file's name, which the PDB keeps.</summary>
    public const string Name = "NativeCompiler.natvis";

    /// <summary>
    /// The file: a string as its text, by its Length; an array's elements by its Length, for each element type (the pattern
    /// NativeCompiler::Array&lt;*&gt;); a delegate's function and target; a descriptor as its type's name.
    /// </summary>
    public const string Text = """
        <?xml version="1.0" encoding="utf-8"?>
        <AutoVisualizer xmlns="http://schemas.microsoft.com/vstudio/debugger/natvis/2010">
          <Type Name="NativeCompiler::String">
            <DisplayString Condition="this == 0">null</DisplayString>
            <DisplayString>{(wchar_t*)chars,[Length]su}</DisplayString>
            <StringView Condition="this != 0">(wchar_t*)chars,[Length]su</StringView>
            <Expand>
              <Item Condition="this != 0" Name="Length">Length</Item>
            </Expand>
          </Type>
          <Type Name="NativeCompiler::Array&lt;*&gt;">
            <DisplayString Condition="this == 0">null</DisplayString>
            <DisplayString>{{ Length={Length} }}</DisplayString>
            <Expand>
              <Item Condition="this != 0" Name="Length">Length</Item>
              <ArrayItems Condition="this != 0">
                <Size>Length</Size>
                <ValuePointer>elements</ValuePointer>
              </ArrayItems>
            </Expand>
          </Type>
          <Type Name="NativeCompiler::Delegate">
            <DisplayString Condition="this == 0">null</DisplayString>
            <DisplayString>{{ Method={Method} Target={Target} }}</DisplayString>
            <Expand>
              <Item Condition="this != 0" Name="Method">Method</Item>
              <Item Condition="this != 0" Name="Target">Target</Item>
            </Expand>
          </Type>
          <Type Name="NativeCompiler::Descriptor">
            <DisplayString Condition="name != 0">{(wchar_t*)name-&gt;chars,[name-&gt;Length]sub}</DisplayString>
            <DisplayString>{{ descriptor }}</DisplayString>
            <Expand>
              <Item Name="base">base</Item>
            </Expand>
          </Type>
        </AutoVisualizer>

        """;
}
