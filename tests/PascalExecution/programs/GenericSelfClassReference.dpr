program GenericSelfClassReference;
{ A generic class's Self given to a TClass in its class method, as dcc64 37.0 gives it (TO-DO-PAS "Native Pascal: A Generic
  Class's Self Given to a TClass Parameter in Its Class Method"): of a generic class with a field of its type parameter,
  instantiated with a string, an Integer, a record, a Byte and a Double, Self given to a TClass parameter, assigned to a
  TClass variable read through a pointer, typecast, returned, and its virtual class method called; a generic descendant's
  class method's Self, its inherited one's; an instance method's ClassType and its Self through a pointer to the generic
  type; a unit's generic class's the same. The classes' names as dcc64 names them. The same at -O0 and -O2. dcc64's
  output. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, GenericSelfClassReferenceUnit;

type
  TPoint2 = record
    X, Y: Integer;
  end;

  TBox<T> = class
    FValue: T;
    class procedure ClassGo;
    class function Me: TClass;
    class function Kind: string; virtual;
    procedure Go;
  end;

  TSub<T> = class(TBox<T>)
    FMore: T;
    class procedure SubGo;
    class function Kind: string; override;
  end;

  TLast<T> = class(TCell<T>)
    FLast: T;
    class function Back: TClass; override;
  end;

procedure L(const Tag: string; C: TClass);
begin
  WriteLn(Tag, ' ', C.ClassName, ' ', C.ClassParent.ClassName);
end;

procedure LO(const Tag: string; C: TClass);
begin
  if C.InheritsFrom(TObject) then
    WriteLn(Tag, ' ', C.ClassName, ' inherits TObject');
end;

class procedure TBox<T>.ClassGo;
var
  C: TClass;
  P: ^TClass;
begin
  L('ClassGo', Self);
  C := Self;
  L('assigned', C);
  P := @C;
  L('pointer', P^);
  LO('again', TClass(Self));
  WriteLn('kind ', Kind);
end;

class function TBox<T>.Me: TClass;
begin
  Result := Self;
end;

class function TBox<T>.Kind: string;
begin
  Result := 'box';
end;

procedure TBox<T>.Go;
var
  Box: TBox<T>;
  P: ^TBox<T>;
begin
  Box := Self;
  P := @Box;
  L('Go', ClassType);
  L('Go pointer', P^.ClassType);
  ClassGo;
end;

class procedure TSub<T>.SubGo;
begin
  L('SubGo', Self);
  ClassGo;
  inherited ClassGo;
end;

class function TSub<T>.Kind: string;
begin
  Result := 'sub';
end;

class function TLast<T>.Back: TClass;
begin
  L('last', Self);
  Result := inherited Back;
end;

var
  B: TBox<Double>;
begin
  TBox<string>.ClassGo;
  TBox<Integer>.ClassGo;
  TBox<TPoint2>.ClassGo;
  L('Me', TBox<Byte>.Me);
  TSub<string>.SubGo;
  B := TBox<Double>.Create;
  B.Go;
  B.Free;
  B := TSub<Double>.Create;
  B.Go;
  B.Free;
  TCell<string>.Show;
  TCell<TPoint2>.Show;
  TLast<Int64>.Show;
  WriteLn(TCell<Integer>.Named, ' ', TLast<string>.Named);
end.
(* Output:
ClassGo TBox<System.string> TObject
assigned TBox<System.string> TObject
pointer TBox<System.string> TObject
again TBox<System.string> inherits TObject
kind box
ClassGo TBox<System.Integer> TObject
assigned TBox<System.Integer> TObject
pointer TBox<System.Integer> TObject
again TBox<System.Integer> inherits TObject
kind box
ClassGo TBox<GenericSelfClassReference.TPoint2> TObject
assigned TBox<GenericSelfClassReference.TPoint2> TObject
pointer TBox<GenericSelfClassReference.TPoint2> TObject
again TBox<GenericSelfClassReference.TPoint2> inherits TObject
kind box
Me TBox<System.Byte> TObject
SubGo TSub<System.string> TBox<System.string>
ClassGo TSub<System.string> TBox<System.string>
assigned TSub<System.string> TBox<System.string>
pointer TSub<System.string> TBox<System.string>
again TSub<System.string> inherits TObject
kind sub
ClassGo TSub<System.string> TBox<System.string>
assigned TSub<System.string> TBox<System.string>
pointer TSub<System.string> TBox<System.string>
again TSub<System.string> inherits TObject
kind sub
Go TBox<System.Double> TObject
Go pointer TBox<System.Double> TObject
ClassGo TBox<System.Double> TObject
assigned TBox<System.Double> TObject
pointer TBox<System.Double> TObject
again TBox<System.Double> inherits TObject
kind box
Go TSub<System.Double> TBox<System.Double>
Go pointer TSub<System.Double> TBox<System.Double>
ClassGo TSub<System.Double> TBox<System.Double>
assigned TSub<System.Double> TBox<System.Double>
pointer TSub<System.Double> TBox<System.Double>
again TSub<System.Double> inherits TObject
kind sub
cell TCell<System.string> TObject TRUE
back TCell<System.string> TObject TRUE
cell TCell<GenericSelfClassReference.TPoint2> TObject TRUE
back TCell<GenericSelfClassReference.TPoint2> TObject TRUE
cell TLast<System.Int64> TCell<System.Int64> TRUE
last TLast<System.Int64> TCell<System.Int64>
back TLast<System.Int64> TCell<System.Int64> TRUE
TCell<System.Integer> TLast<System.string>
*)
