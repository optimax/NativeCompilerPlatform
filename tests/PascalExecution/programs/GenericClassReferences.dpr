program GenericClassReferences;
{ Generic classes' instances named as values (TO-DO-PAS "Native Pascal: Generic Instances as Class References"): of one
  and of two type parameters, one with another instance as its argument, a descendant's; passed to a TClass parameter
  and to a class of T parameter, assigned to class references, compared with = and <> on either side, the right side of
  is, InheritsFrom's argument, in an array of const, their class methods and virtual constructors called through them,
  and a message class of System.Messaging named so. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Generics.Collections, System.Messaging;

type
  TBox<T> = class
    Value: T;
    constructor Create; virtual;
    class function Describe: string; virtual;
  end;

  TBoxClass = class of TBox<Integer>;

  TLabeledBox<T> = class(TBox<T>)
    constructor Create; override;
    class function Describe: string; override;
  end;

  TPair<K, V> = class
    Key: K;
    Value: V;
  end;

constructor TBox<T>.Create;
begin
  inherited Create;
  Value := Default(T);
end;

class function TBox<T>.Describe: string;
begin
  Result := 'box ' + ClassName;
end;

constructor TLabeledBox<T>.Create;
begin
  inherited Create;
end;

class function TLabeledBox<T>.Describe: string;
begin
  Result := 'labeled ' + ClassName;
end;

procedure Show(C: TClass);
begin
  WriteLn(C.ClassName, ' ', C.ClassParent.ClassName);
end;

function Make(C: TBoxClass): TBox<Integer>;
begin
  Result := C.Create;
end;

var
  C: TClass;
  B: TBoxClass;
  Box: TBox<Integer>;
  Heard: string;
  Listener: TMessageListener;
  Id: Integer;

begin
  Show(TBox<Integer>);
  Show(TBox<string>);
  Show(TPair<string, Integer>);
  Show(TBox<TPair<Integer, Double>>);
  Show(TLabeledBox<Integer>);
  C := TBox<Integer>;
  WriteLn(C.ClassName, ' ', C = TBox<Integer>, ' ', TBox<Integer> = C, ' ', C <> TBox<string>, ' ', TBox<string> <> C);
  B := TLabeledBox<Integer>;
  WriteLn(B.ClassName, ' ', B.Describe, ' ', TBox<Integer>.Describe, ' ', TLabeledBox<Integer>.Describe);
  WriteLn(B.InheritsFrom(TBox<Integer>), ' ', TBox<Integer>.InheritsFrom(TLabeledBox<Integer>), ' ',
    TLabeledBox<Integer>.InheritsFrom(TBox<Integer>), ' ', TLabeledBox<string>.InheritsFrom(TBox<Integer>));
  Box := Make(TLabeledBox<Integer>);
  WriteLn(Box.ClassName, ' ', Box is TLabeledBox<Integer>, ' ', Box is TBox<Integer>, ' ', Box.ClassType = TLabeledBox<Integer>);
  Box.Free;
  Box := Make(TBox<Integer>);
  WriteLn(Box.ClassName, ' ', Box is TLabeledBox<Integer>, ' ', Box.ClassType = TBox<Integer>);
  Box.Free;
  WriteLn(Format('%s and %s', [TBox<Integer>.ClassName, TPair<Integer, string>.ClassName]));
  Heard := '';
  Listener := procedure(const Sender: TObject; const M: TMessage)
    begin
      Heard := Heard + (M as TMessage<string>).Value + ';';
    end;
  Id := TMessageManager.DefaultManager.SubscribeToMessage(TMessage<string>, Listener);
  TMessageManager.DefaultManager.SendMessage(nil, TMessage<string>.Create('heard'));
  TMessageManager.DefaultManager.SendMessage(nil, TMessage<Integer>.Create(1));
  TMessageManager.DefaultManager.Unsubscribe(TMessage<string>, Id);
  TMessageManager.DefaultManager.SendMessage(nil, TMessage<string>.Create('not heard'));
  WriteLn(Id, ' ', Heard);
end.

(* Output:
TBox<System.Integer> TObject
TBox<System.string> TObject
TPair<System.string,System.Integer> TObject
TBox<GenericClassReferences.TPair<System.Integer,System.Double>> TObject
TLabeledBox<System.Integer> TBox<System.Integer>
TBox<System.Integer> TRUE TRUE TRUE TRUE
TLabeledBox<System.Integer> labeled TLabeledBox<System.Integer> box TBox<System.Integer> labeled TLabeledBox<System.Integer>
TRUE FALSE TRUE FALSE
TLabeledBox<System.Integer> TRUE TRUE TRUE
TBox<System.Integer> FALSE TRUE
TBox<System.Integer> and TPair<System.Integer,System.string>
1 heard;
*)
