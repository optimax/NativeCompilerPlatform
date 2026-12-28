// Message methods (TO-DO-PAS "Native Pascal: Message Methods and TObject.Dispatch"). A method declared with the message
// directive handles that message when TObject.Dispatch is given a record whose first Word is it: Dispatch calls the
// operation dispatch-message, HNIR's ClassHandleCall(Dispatch), which searches the message tables of the object's class and
// its ancestors, the nearest first, calls the first method of the message, and gives false where none has one, for Dispatch to
// call DefaultHandler (Documents/architecture/object-model-v1-draft.md, sections 4.2 and 4.8). A class's message table is its
// ClassDef.Messages, each of its own message methods through an instance function of the class ($message.<function>) that
// gives the method the record its parameter takes where the message's address points. Called by name a message method is an
// ordinary static method, as Delphi's; an override of one is a message method of the same message (the binder's
// CreateRoutine), and a bare inherited in one calls the ancestor's of the same message or DefaultHandler (BindBareInherited),
// with the record as that method's parameter takes it (InheritedCall). ClassOf lowers each class's message methods.

using System.Collections.Immutable;
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Binding;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    /// <summary>
    /// A class's message table (ClassDef.Messages): its own message methods of a var or out parameter, in their order, the first of
    /// an id where two have it, each through its instance function $message.&lt;function&gt;(Self, message), written here, which calls
    /// the method with what message points to as its parameter takes it. Of a template class, the instance function it owns has
    /// Self of the class at its type parameters and calls the method's template with them, which the platform's pass makes with
    /// each instance (TO-DO-PAS "Native Pascal: Generic Classes as Templates, Step 4: The Rest of the Information").
    /// </summary>
    ImmutableArray<MessageMethod> MessagesOf(TypeSymbol root, string className)
    {
        var messages = ImmutableArray.CreateBuilder<MessageMethod>();
        var ids = new HashSet<int>();
        bool isTemplate = IsClassDefinition(root);
        if (isTemplate) definingClassTemplates++;
        try
        {
            foreach (var symbol in root.Members?.Symbols ?? [])
            {
                if (symbol is not RoutineSymbol { MessageId: { } message, Arity: 0 } method || method.Parameters.Count != 1
                    || method.Parameters[0] is not { Modifier: ParameterModifier.Var or ParameterModifier.Out } parameter || !ids.Add((int)message)) continue;
                var function = FunctionOf(method);
                var name = "$message." + function;
                Expr record = parameter.Type is null ? new ParamRef("message")
                    : new Deref(new H.Convert(new ParamRef("message"), new PointerType(Lower(parameter.Type, method.Declaration))));
                var self = ThunkSelf(className);
                functions.Add(new Function(name, FunctionKind.Instance, className, [new Parameter("Self", self), new Parameter("message", BytePointer)],
                    HType.Void, [], H.Block.Of(new ExprStmt(new H.Call(function, [new ParamRef("Self"), record]) { TypeArguments = TemplateArgumentsOf(method, method.Declaration) }))));
                messages.Add(new MessageMethod((int)message, name));
            }
        }
        finally { if (isTemplate) definingClassTemplates--; }
        return messages.ToImmutable();
    }

    /// <summary>
    /// Whether a bare inherited's routine is DefaultHandler called from a message method that no ancestor's handles: called
    /// through the object's class, as Delphi's is, which reaches the class's own DefaultHandler.
    /// </summary>
    bool MessageDefault(RoutineSymbol routine) =>
        routine.MessageId is null && current.Routine is { } method && ClassOwner(method) is { } owner && Binder.MessageOf(owner, method) is not null;

    /// <summary>
    /// A bare inherited's var or out parameter passed on to a parameter of another type or an untyped one, an ancestor's
    /// message method's or DefaultHandler's: where it points, as that parameter takes it.
    /// </summary>
    Expr PassedOn(ParameterSymbol parameter, ParameterSymbol target, SyntaxNode at)
    {
        Expr address;
        if (parameter.Type is not null) address = new H.AddressOf(ParameterRef(parameter, at));
        else if (parameter.Container == current.Routine && current.TryGetName(parameter, out var name)) address = new ParamRef(name);
        else return Refused(at, "a nested routine's use of its outer routine's parameters");
        if (target.Type is not null) return new Deref(new H.Convert(address, new PointerType(Lower(target.Type, at))));
        return parameter.Type is null ? address : new H.Convert(address, BytePointer);
    }
}
