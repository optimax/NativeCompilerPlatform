// The nodes an HNIR node holds, without reflection (TO-DO "Self-Hosting: HNIR's Nodes Without Reflection"): each node's
// children that are nodes of the model, or arrays of them, its types excepted, in the order reflection gives its
// properties (a record's positional ones first), nulls and default arrays left out. A native program has no reflection
// over the model, so the frontend's first-use initialization walks through this. tests\IRVerifier compares it with
// reflection for every node type: a node or a property added to the model needs its case here.
using System.Collections.Immutable;

namespace NativeCompiler.Hnir;

public static class Nodes
{
    /// <summary>The node's children, in order.</summary>
    public static IEnumerable<object> Children(object node)
    {
        var children = new List<object>();
        AddChildren(node, children);
        return children;
    }

    /// <summary>
    /// The node's children, in order, added to a list: a walk keeps one, where an iterator for each node would be an object
    /// each, which natively the compiler never frees (TO-DO "Self-Hosting: The Compiler's Memory").
    /// </summary>
    public static void AddChildren(object node, List<object> children)
    {
        switch (node)
        {
            case AddressOf n:
                if (n.Place is not null) children.Add(n.Place);
                break;
            case ArrayElement n:
                if (n.Array is not null) children.Add(n.Array);
                if (n.Index is not null) children.Add(n.Index);
                break;
            case ArrayIsUnique n:
                if (n.Array is not null) children.Add(n.Array);
                break;
            case ArrayLength n:
                if (n.Array is not null) children.Add(n.Array);
                break;
            case Assign n:
                if (n.Target is not null) children.Add(n.Target);
                if (n.Value is not null) children.Add(n.Value);
                break;
            case Atomic n:
                if (n.Place is not null) children.Add(n.Place);
                if (n.Value is not null) children.Add(n.Value);
                if (n.Comparand is not null) children.Add(n.Comparand);
                break;
            case Binary n:
                if (n.Left is not null) children.Add(n.Left);
                if (n.Right is not null) children.Add(n.Right);
                break;
            case BindRef n:
                if (n.Place is not null) children.Add(n.Place);
                break;
            case BitCast n:
                if (n.Value is not null) children.Add(n.Value);
                break;
            case Block n:
                if (!n.Statements.IsDefault) foreach (var c in n.Statements) if (c is not null) children.Add(c);
                break;
            case Box n:
                if (n.Value is not null) children.Add(n.Value);
                break;
            case BreakableBlock n:
                if (n.Body is not null) children.Add(n.Body);
                break;
            case Call n:
                if (!n.Arguments.IsDefault) foreach (var c in n.Arguments) if (c is not null) children.Add(c);
                break;
            case RegionCall n:
                if (!n.Arguments.IsDefault) foreach (var c in n.Arguments) if (c is not null) children.Add(c);
                break;
            case ElementTypeCall n:
                if (!n.Arguments.IsDefault) foreach (var c in n.Arguments) if (c is not null) children.Add(c);
                break;
            case ClassHandleCall n:
                if (!n.Arguments.IsDefault) foreach (var c in n.Arguments) if (c is not null) children.Add(c);
                break;
            case ClassOf n:
                if (n.Instance is not null) children.Add(n.Instance);
                break;
            case NewThrough n:
                if (n.Handle is not null) children.Add(n.Handle);
                if (!n.Arguments.IsDefault) foreach (var c in n.Arguments) if (c is not null) children.Add(c);
                break;
            case BeginInstance n:
                if (n.Handle is not null) children.Add(n.Handle);
                if (n.Memory is not null) children.Add(n.Memory);
                break;
            case CombineDelegates n:
                if (n.Left is not null) children.Add(n.Left);
                if (n.Right is not null) children.Add(n.Right);
                break;
            case DelegatesEqual n:
                if (n.Left is not null) children.Add(n.Left);
                if (n.Right is not null) children.Add(n.Right);
                break;
            case DelegateCode n:
                if (n.Delegate is not null) children.Add(n.Delegate);
                break;
            case DelegateTarget n:
                if (n.Delegate is not null) children.Add(n.Delegate);
                break;
            case DelegateOf n:
                if (n.Code is not null) children.Add(n.Code);
                if (n.Target is not null) children.Add(n.Target);
                break;
            case Conditional n:
                if (n.Condition is not null) children.Add(n.Condition);
                if (n.Then is not null) children.Add(n.Then);
                if (n.Else is not null) children.Add(n.Else);
                break;
            case ConstrainedCall n:
                if (!n.Arguments.IsDefault) foreach (var c in n.Arguments) if (c is not null) children.Add(c);
                break;
            case Convert n:
                if (n.Value is not null) children.Add(n.Value);
                break;
            case CopyOf n:
                if (n.Object is not null) children.Add(n.Object);
                break;
            case Deref n:
                if (n.Pointer is not null) children.Add(n.Pointer);
                break;
            case ExprStmt n:
                if (n.Expression is not null) children.Add(n.Expression);
                break;
            case FailFast n:
                if (n.Message is not null) children.Add(n.Message);
                break;
            case FieldRef n:
                if (n.Instance is not null) children.Add(n.Instance);
                break;
            case Free n:
                if (n.Instance is not null) children.Add(n.Instance);
                break;
            case EndInstance n:
                if (n.Instance is not null) children.Add(n.Instance);
                break;
            case HasValue n:
                if (n.Nullable is not null) children.Add(n.Nullable);
                break;
            case IdentityHash n:
                if (n.Instance is not null) children.Add(n.Instance);
                break;
            case If n:
                if (n.Condition is not null) children.Add(n.Condition);
                if (n.Then is not null) children.Add(n.Then);
                if (n.Else is not null) children.Add(n.Else);
                break;
            case Invoke n:
                if (n.Delegate is not null) children.Add(n.Delegate);
                if (!n.Arguments.IsDefault) foreach (var c in n.Arguments) if (c is not null) children.Add(c);
                break;
            case GivenCall n:
                if (n.Call is not null) children.Add(n.Call);
                if (n.Storage is not null) children.Add(n.Storage);
                break;
            case IsInstance n:
                if (n.Value is not null) children.Add(n.Value);
                break;
            case MakeDelegate n:
                if (n.Target is not null) children.Add(n.Target);
                break;
            case MakeNullable n:
                if (n.Value is not null) children.Add(n.Value);
                break;
            case MakeVector n:
                if (!n.Elements.IsDefault) foreach (var c in n.Elements) if (c is not null) children.Add(c);
                break;
            case New n:
                if (!n.Arguments.IsDefault) foreach (var c in n.Arguments) if (c is not null) children.Add(c);
                break;
            case NewArray n:
                if (n.Length is not null) children.Add(n.Length);
                break;
            case Release n:
                if (n.Value is not null) children.Add(n.Value);
                break;
            case RemoveDelegate n:
                if (n.Source is not null) children.Add(n.Source);
                if (n.Value is not null) children.Add(n.Value);
                break;
            case ResizeArray n:
                if (n.Array is not null) children.Add(n.Array);
                if (n.Length is not null) children.Add(n.Length);
                break;
            case Retain n:
                if (n.Value is not null) children.Add(n.Value);
                break;
            case Return n:
                if (n.Value is not null) children.Add(n.Value);
                break;
            case Sequence n:
                if (!n.Statements.IsDefault) foreach (var c in n.Statements) if (c is not null) children.Add(c);
                if (n.Value is not null) children.Add(n.Value);
                break;
            case SquareRoot n:
                if (n.Value is not null) children.Add(n.Value);
                break;
            case FusedMultiplyAdd n:
                if (n.X is not null) children.Add(n.X);
                if (n.Y is not null) children.Add(n.Y);
                if (n.Z is not null) children.Add(n.Z);
                break;
            case MultiplyHigh n:
                if (n.Left is not null) children.Add(n.Left);
                if (n.Right is not null) children.Add(n.Right);
                break;
            case LeadingZeroCount n:
                if (n.Value is not null) children.Add(n.Value);
                break;
            case StackAlloc n:
                if (n.Count is not null) children.Add(n.Count);
                break;
            case StoreUncounted n:
                if (n.Pointer is not null) children.Add(n.Pointer);
                if (n.Value is not null) children.Add(n.Value);
                break;
            case StringChar n:
                if (n.String is not null) children.Add(n.String);
                if (n.Index is not null) children.Add(n.Index);
                break;
            case StringLength n:
                if (n.String is not null) children.Add(n.String);
                break;
            case StringOf n:
                if (n.Source is not null) children.Add(n.Source);
                if (n.Start is not null) children.Add(n.Start);
                if (n.Length is not null) children.Add(n.Length);
                break;
            case Take n:
                if (n.Place is not null) children.Add(n.Place);
                break;
            case UniqueString n:
                if (n.Place is not null) children.Add(n.Place);
                if (n.Length is not null) children.Add(n.Length);
                break;
            case Throw n:
                if (n.Exception is not null) children.Add(n.Exception);
                break;
            case ThrowExpression n:
                if (n.Exception is not null) children.Add(n.Exception);
                break;
            case Try n:
                if (n.Body is not null) children.Add(n.Body);
                if (!n.Catches.IsDefault) foreach (var c in n.Catches) if (c is not null) children.Add(c);
                if (n.Finally is not null) children.Add(n.Finally);
                break;
            case TypeNameOf n:
                if (n.Instance is not null) children.Add(n.Instance);
                break;
            case TypeTest n:
                if (n.Value is not null) children.Add(n.Value);
                break;
            case Unary n:
                if (n.Operand is not null) children.Add(n.Operand);
                break;
            case Unbox n:
                if (n.Object is not null) children.Add(n.Object);
                break;
            case ValueOf n:
                if (n.Nullable is not null) children.Add(n.Nullable);
                break;
            case ValueHook n:
                if (n.Place is not null) children.Add(n.Place);
                if (n.Source is not null) children.Add(n.Source);
                break;
            case VectorElement n:
                if (n.Vector is not null) children.Add(n.Vector);
                if (n.Index is not null) children.Add(n.Index);
                break;
            case VirtualCall n:
                if (!n.Arguments.IsDefault) foreach (var c in n.Arguments) if (c is not null) children.Add(c);
                break;
            case While n:
                if (n.Condition is not null) children.Add(n.Condition);
                if (n.Body is not null) children.Add(n.Body);
                if (n.Step is not null) children.Add(n.Step);
                break;
            case ArrayInterface n:
                if (!n.Implementations.IsDefault) foreach (var c in n.Implementations) if (c is not null) children.Add(c);
                break;
            case Catch n:
                if (n.Filter is not null) children.Add(n.Filter);
                if (n.Body is not null) children.Add(n.Body);
                break;
            case ClassDef n:
                if (!n.Fields.IsDefault) foreach (var c in n.Fields) if (c is not null) children.Add(c);
                if (!n.Implementations.IsDefault) foreach (var c in n.Implementations) if (c is not null) children.Add(c);
                if (!n.TypeParameters.IsDefault) foreach (var c in n.TypeParameters) if (c is not null) children.Add(c);
                if (!n.Messages.IsDefault) foreach (var c in n.Messages) if (c is not null) children.Add(c);
                if (!n.Delegations.IsDefault) foreach (var c in n.Delegations) if (c is not null) children.Add(c);
                if (n.OwnConstructors is not null) children.Add(n.OwnConstructors);
                if (!n.Slots.IsDefault) foreach (var c in n.Slots) if (c is not null) children.Add(c);
                break;
            case Function n:
                if (!n.Parameters.IsDefault) foreach (var c in n.Parameters) if (c is not null) children.Add(c);
                if (!n.Locals.IsDefault) foreach (var c in n.Locals) if (c is not null) children.Add(c);
                if (n.Body is not null) children.Add(n.Body);
                if (!n.TypeParameters.IsDefault) foreach (var c in n.TypeParameters) if (c is not null) children.Add(c);
                break;
            case Global n:
                if (n.Initial is not null) children.Add(n.Initial);
                if (!n.TypeParameters.IsDefault) foreach (var c in n.TypeParameters) if (c is not null) children.Add(c);
                break;
            case InterfaceDef n:
                if (!n.TypeParameters.IsDefault) foreach (var c in n.TypeParameters) if (c is not null) children.Add(c);
                break;
            case Module n:
                if (!n.Classes.IsDefault) foreach (var c in n.Classes) if (c is not null) children.Add(c);
                if (!n.Structs.IsDefault) foreach (var c in n.Structs) if (c is not null) children.Add(c);
                if (!n.Interfaces.IsDefault) foreach (var c in n.Interfaces) if (c is not null) children.Add(c);
                if (!n.Functions.IsDefault) foreach (var c in n.Functions) if (c is not null) children.Add(c);
                if (!n.Exports.IsDefault) foreach (var c in n.Exports) if (c is not null) children.Add(c);
                if (!n.Globals.IsDefault) foreach (var c in n.Globals) if (c is not null) children.Add(c);
                if (!n.ValueMethods.IsDefault) foreach (var c in n.ValueMethods) if (c is not null) children.Add(c);
                if (!n.ArrayInterfaces.IsDefault) foreach (var c in n.ArrayInterfaces) if (c is not null) children.Add(c);
                if (!n.ValueInterfaces.IsDefault) foreach (var c in n.ValueInterfaces) if (c is not null) children.Add(c);
                if (!n.RootMethods.IsDefault) foreach (var c in n.RootMethods) if (c is not null) children.Add(c);
                if (!n.Languages.IsDefault) foreach (var c in n.Languages) if (c is not null) children.Add(c);
                if (!n.SourceFiles.IsDefault) foreach (var c in n.SourceFiles) if (c is not null) children.Add(c);
                if (!n.Enums.IsDefault) foreach (var c in n.Enums) if (c is not null) children.Add(c);
                if (!n.TypeInfos.IsDefault) foreach (var c in n.TypeInfos) if (c is not null) children.Add(c);
                if (n.ExceptionModel is not null) children.Add(n.ExceptionModel);
                if (n.ExceptionHooks is not null) children.Add(n.ExceptionHooks);
                break;
            case ExceptionModel n:
                if (!n.SharedClasses.IsDefault) foreach (var c in n.SharedClasses) if (c is not null) children.Add(c);
                break;
            case TypeInfoEntry n:
                if (!n.TypeParameters.IsDefault) foreach (var c in n.TypeParameters) if (c is not null) children.Add(c);
                break;
            case Parameter n:
                if (n.Debug is not null) children.Add(n.Debug);
                break;
            case Local n:
                if (n.Debug is not null) children.Add(n.Debug);
                break;
            case VariableDebug n:
                if (!n.Held.IsDefault) foreach (var c in n.Held) if (c is not null) children.Add(c);
                break;
            case HeldVariable n:
                if (n.Debug is not null) children.Add(n.Debug);
                break;
            case EnumDef n:
                if (!n.Members.IsDefault) foreach (var c in n.Members) if (c is not null) children.Add(c);
                break;
            case StructDef n:
                if (!n.Fields.IsDefault) foreach (var c in n.Fields) if (c is not null) children.Add(c);
                if (!n.TypeParameters.IsDefault) foreach (var c in n.TypeParameters) if (c is not null) children.Add(c);
                if (!n.Implementations.IsDefault) foreach (var c in n.Implementations) if (c is not null) children.Add(c);
                break;
            case ValueInterface n:
                if (!n.Implementations.IsDefault) foreach (var c in n.Implementations) if (c is not null) children.Add(c);
                break;
        }
    }
}
