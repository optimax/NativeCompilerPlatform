program GenericTypeQueries;
{ SizeOf, Default, IsManagedType and HasWeakRef of a type parameter (TO-DO-PAS "Native Pascal: SizeOf, Default, IsManagedType
  and HasWeakRef of a Type Parameter"; Documents/architecture/generics-v1-draft.md, sections 12.7 and 12.11, item 5): of a
  generic method's and a generic class's type parameter given each kind of type, beside the same of the type itself, and
  Default(T) of each kind given back by a generic function, a managed record's begun by its Initialize. SizeOf(T) is HNIR's
  SizeOf of the argument's type, the platform's, as a template's will be. dcc64 37.0's output, but for the platform's sizes
  (an interface 16 bytes, a Variant holding one 32, a method pointer 8 and a record or an array holding one 8 smaller: the
  Dialect's section 2, the Language Reference's section 16, item 27) and IsManagedType of a record or a static array
  holding a method pointer or a plain procedural value that is a delegate (THook, TPlainRec, TDeep, THooks2), True, the
  delegate being counted, where dcc64's is False (the Language Reference's section 16, item 195); a record's field of a
  stdcall procedural type is a code pointer (TCodeRec), False as dcc64's. Written for these checks. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Variants;

type
  TNotify = procedure(Sender: TObject) of object;
  TPlain = procedure(X: Integer);
  TCode = procedure(X: Integer); stdcall;
  TRef = reference to procedure;
  TColor = (Red, Green, Blue);
  TCount = type Integer;
  TPoint = record X, Y: Integer; end;
  TNamed = record Name: string; N: Integer; end;
  THook = record Hook: TNotify; end;
  TPlainRec = record P: TPlain; end;
  TCodeRec = record C: TCode; end;
  TRefRec = record R: TRef; end;
  TObjRec = record O: TObject; end;
  TDeep = record Inner: THook; end;
  TManaged = record
    X: Integer;
    class operator Initialize(out R: TManaged);
    class operator Finalize(var R: TManaged);
  end;
  TStrings2 = array[0..1] of string;
  THooks2 = array[0..1] of TNotify;
  TInts3 = array[0..2] of Integer;
  TSet = set of TColor;
  TBigSet = set of 0..20;
  TInts = array of Integer;
  TShort = string[10];
  TPacked = packed record B: Byte; I: Integer; end;
  TBase = class end;
  TBaseClass = class of TBase;
  IThing = interface end;

class operator TManaged.Initialize(out R: TManaged);
begin
  R.X := 7;
end;

class operator TManaged.Finalize(var R: TManaged);
begin
end;

type
  TQuery = class
    class procedure Show<T>(const Name: string; Size: Integer; Managed: Boolean);
    class function Made<T>: T;
  end;

  TBox<T> = class
    class procedure Show(const Name: string);
  end;

class procedure TQuery.Show<T>(const Name: string; Size: Integer; Managed: Boolean);
begin
  WriteLn(Name, ': ', SizeOf(T), ' ', IsManagedType(T), ' ', HasWeakRef(T), ' | ', Size, ' ', Managed);
end;

class function TQuery.Made<T>: T;
begin
  Result := Default(T);
end;

class procedure TBox<T>.Show(const Name: string);
var
  Value: T;
begin
  WriteLn(Name, ' in a class: ', SizeOf(T), ' ', SizeOf(Value), ' ', IsManagedType(T), ' ', HasWeakRef(T));
end;

var
  Hook: THook;
  Notify: TNotify;
  Plain: TPlain;
  Obj: TObject;
  V: Variant;
begin
  TQuery.Show<Integer>('Integer', SizeOf(Integer), IsManagedType(Integer));
  TQuery.Show<Byte>('Byte', SizeOf(Byte), IsManagedType(Byte));
  TQuery.Show<Int64>('Int64', SizeOf(Int64), IsManagedType(Int64));
  TQuery.Show<NativeInt>('NativeInt', SizeOf(NativeInt), IsManagedType(NativeInt));
  TQuery.Show<Boolean>('Boolean', SizeOf(Boolean), IsManagedType(Boolean));
  TQuery.Show<Char>('Char', SizeOf(Char), IsManagedType(Char));
  TQuery.Show<AnsiChar>('AnsiChar', SizeOf(AnsiChar), IsManagedType(AnsiChar));
  TQuery.Show<Double>('Double', SizeOf(Double), IsManagedType(Double));
  TQuery.Show<Extended>('Extended', SizeOf(Extended), IsManagedType(Extended));
  TQuery.Show<Single>('Single', SizeOf(Single), IsManagedType(Single));
  TQuery.Show<Currency>('Currency', SizeOf(Currency), IsManagedType(Currency));
  TQuery.Show<Comp>('Comp', SizeOf(Comp), IsManagedType(Comp));
  TQuery.Show<Real48>('Real48', SizeOf(Real48), IsManagedType(Real48));
  TQuery.Show<TColor>('TColor', SizeOf(TColor), IsManagedType(TColor));
  TQuery.Show<TCount>('TCount', SizeOf(TCount), IsManagedType(TCount));
  TQuery.Show<string>('string', SizeOf(string), IsManagedType(string));
  TQuery.Show<AnsiString>('AnsiString', SizeOf(AnsiString), IsManagedType(AnsiString));
  TQuery.Show<WideString>('WideString', SizeOf(WideString), IsManagedType(WideString));
  TQuery.Show<ShortString>('ShortString', SizeOf(ShortString), IsManagedType(ShortString));
  TQuery.Show<TShort>('TShort', SizeOf(TShort), IsManagedType(TShort));
  TQuery.Show<Variant>('Variant', SizeOf(Variant), IsManagedType(Variant));
  TQuery.Show<OleVariant>('OleVariant', SizeOf(OleVariant), IsManagedType(OleVariant));
  TQuery.Show<Pointer>('Pointer', SizeOf(Pointer), IsManagedType(Pointer));
  TQuery.Show<PInteger>('PInteger', SizeOf(PInteger), IsManagedType(PInteger));
  TQuery.Show<TObject>('TObject', SizeOf(TObject), IsManagedType(TObject));
  TQuery.Show<TBaseClass>('TBaseClass', SizeOf(TBaseClass), IsManagedType(TBaseClass));
  TQuery.Show<IThing>('IThing', SizeOf(IThing), IsManagedType(IThing));
  TQuery.Show<TNotify>('TNotify', SizeOf(TNotify), IsManagedType(TNotify));
  TQuery.Show<TPlain>('TPlain', SizeOf(TPlain), IsManagedType(TPlain));
  TQuery.Show<TRef>('TRef', SizeOf(TRef), IsManagedType(TRef));
  TQuery.Show<TPoint>('TPoint', SizeOf(TPoint), IsManagedType(TPoint));
  TQuery.Show<TNamed>('TNamed', SizeOf(TNamed), IsManagedType(TNamed));
  TQuery.Show<THook>('THook', SizeOf(THook), IsManagedType(THook));
  TQuery.Show<TPlainRec>('TPlainRec', SizeOf(TPlainRec), IsManagedType(TPlainRec));
  TQuery.Show<TCodeRec>('TCodeRec', SizeOf(TCodeRec), IsManagedType(TCodeRec));
  TQuery.Show<TRefRec>('TRefRec', SizeOf(TRefRec), IsManagedType(TRefRec));
  TQuery.Show<TObjRec>('TObjRec', SizeOf(TObjRec), IsManagedType(TObjRec));
  TQuery.Show<TDeep>('TDeep', SizeOf(TDeep), IsManagedType(TDeep));
  TQuery.Show<TManaged>('TManaged', SizeOf(TManaged), IsManagedType(TManaged));
  TQuery.Show<TStrings2>('TStrings2', SizeOf(TStrings2), IsManagedType(TStrings2));
  TQuery.Show<THooks2>('THooks2', SizeOf(THooks2), IsManagedType(THooks2));
  TQuery.Show<TInts3>('TInts3', SizeOf(TInts3), IsManagedType(TInts3));
  TQuery.Show<TSet>('TSet', SizeOf(TSet), IsManagedType(TSet));
  TQuery.Show<TBigSet>('TBigSet', SizeOf(TBigSet), IsManagedType(TBigSet));
  TQuery.Show<TInts>('TInts', SizeOf(TInts), IsManagedType(TInts));
  TQuery.Show<TPacked>('TPacked', SizeOf(TPacked), IsManagedType(TPacked));
  TQuery.Show<TArray<string>>('TArray<string>', SizeOf(TArray<string>), IsManagedType(TArray<string>));
  TQuery.Show<TBox<Integer>>('TBox<Integer>', SizeOf(TBox<Integer>), IsManagedType(TBox<Integer>));
  TBox<Integer>.Show('Integer');
  TBox<string>.Show('string');
  TBox<TNotify>.Show('TNotify');
  TBox<THook>.Show('THook');
  TBox<TManaged>.Show('TManaged');
  TBox<TPoint>.Show('TPoint');
  TBox<TRef>.Show('TRef');
  TBox<Variant>.Show('Variant');
  TBox<TPacked>.Show('TPacked');
  TBox<TBigSet>.Show('TBigSet');
  WriteLn('Default: ', TQuery.Made<Integer>, ' [', TQuery.Made<string>, '] ', TQuery.Made<Double>:0:1, ' ', TQuery.Made<Boolean>, ' ',
    Ord(TQuery.Made<TColor>), ' ', TQuery.Made<TPoint>.X, ' ', TQuery.Made<TPoint>.Y, ' ', TQuery.Made<TManaged>.X, ' ',
    TQuery.Made<TNamed>.Name = '', ' ', Length(TQuery.Made<TInts>), ' ', TQuery.Made<TShort> = '');
  Hook := TQuery.Made<THook>;
  Notify := TQuery.Made<TNotify>();
  Plain := TQuery.Made<TPlain>();
  Obj := TQuery.Made<TObject>;
  V := TQuery.Made<Variant>;
  WriteLn('Default: ', Assigned(Hook.Hook), ' ', Assigned(Notify), ' ', Assigned(Plain), ' ', Obj = nil, ' ', VarIsEmpty(V), ' ',
    TQuery.Made<IThing> = nil, ' ', TQuery.Made<TSet> = [], ' ', TQuery.Made<TCount>);
end.

(* Output:
Integer: 4 FALSE FALSE | 4 FALSE
Byte: 1 FALSE FALSE | 1 FALSE
Int64: 8 FALSE FALSE | 8 FALSE
NativeInt: 8 FALSE FALSE | 8 FALSE
Boolean: 1 FALSE FALSE | 1 FALSE
Char: 2 FALSE FALSE | 2 FALSE
AnsiChar: 1 FALSE FALSE | 1 FALSE
Double: 8 FALSE FALSE | 8 FALSE
Extended: 8 FALSE FALSE | 8 FALSE
Single: 4 FALSE FALSE | 4 FALSE
Currency: 8 FALSE FALSE | 8 FALSE
Comp: 8 FALSE FALSE | 8 FALSE
Real48: 6 FALSE FALSE | 6 FALSE
TColor: 1 FALSE FALSE | 1 FALSE
TCount: 4 FALSE FALSE | 4 FALSE
string: 8 TRUE FALSE | 8 TRUE
AnsiString: 8 TRUE FALSE | 8 TRUE
WideString: 8 TRUE FALSE | 8 TRUE
ShortString: 256 FALSE FALSE | 256 FALSE
TShort: 11 FALSE FALSE | 11 FALSE
Variant: 32 TRUE FALSE | 32 TRUE
OleVariant: 32 TRUE FALSE | 32 TRUE
Pointer: 8 FALSE FALSE | 8 FALSE
PInteger: 8 FALSE FALSE | 8 FALSE
TObject: 8 FALSE FALSE | 8 FALSE
TBaseClass: 8 FALSE FALSE | 8 FALSE
IThing: 16 TRUE FALSE | 16 TRUE
TNotify: 8 FALSE FALSE | 8 FALSE
TPlain: 8 FALSE FALSE | 8 FALSE
TRef: 8 TRUE FALSE | 8 TRUE
TPoint: 8 FALSE FALSE | 8 FALSE
TNamed: 16 TRUE FALSE | 16 TRUE
THook: 8 TRUE FALSE | 8 TRUE
TPlainRec: 8 TRUE FALSE | 8 TRUE
TCodeRec: 8 FALSE FALSE | 8 FALSE
TRefRec: 8 TRUE FALSE | 8 TRUE
TObjRec: 8 FALSE FALSE | 8 FALSE
TDeep: 8 TRUE FALSE | 8 TRUE
TManaged: 4 TRUE FALSE | 4 TRUE
TStrings2: 16 TRUE FALSE | 16 TRUE
THooks2: 16 TRUE FALSE | 16 TRUE
TInts3: 12 FALSE FALSE | 12 FALSE
TSet: 1 FALSE FALSE | 1 FALSE
TBigSet: 4 FALSE FALSE | 4 FALSE
TInts: 8 TRUE FALSE | 8 TRUE
TPacked: 5 FALSE FALSE | 5 FALSE
TArray<string>: 8 TRUE FALSE | 8 TRUE
TBox<Integer>: 8 FALSE FALSE | 8 FALSE
Integer in a class: 4 4 FALSE FALSE
string in a class: 8 8 TRUE FALSE
TNotify in a class: 8 8 FALSE FALSE
THook in a class: 8 8 TRUE FALSE
TManaged in a class: 4 4 TRUE FALSE
TPoint in a class: 8 8 FALSE FALSE
TRef in a class: 8 8 TRUE FALSE
Variant in a class: 32 32 TRUE FALSE
TPacked in a class: 5 5 FALSE FALSE
TBigSet in a class: 4 4 FALSE FALSE
Default: 0 [] 0.0 FALSE 0 0 0 7 TRUE 0 TRUE
Default: FALSE FALSE FALSE TRUE TRUE TRUE TRUE 0
*)
