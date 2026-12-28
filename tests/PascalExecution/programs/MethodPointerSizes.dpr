program MethodPointerSizes;

(* A method pointer's size and its comparers (TO-DO-PAS "Native Pascal: SizeOf of a Method Pointer Type Beside Its Value's
   Bytes"): SizeOf of method pointer types, of a type parameter given one, of a record holding one and of a static array of
   them, where the record's next field is, and System.Rtti's TypeSize of one; TEqualityComparer<TMethodPointer>'s Equals
   and GetHashCode and TComparer<TMethodPointer>'s Compare of two equal method pointers (made apart of one object's method,
   and a copy), of two different ones (another method, another object) and of nil; TList<TMethodPointer>'s IndexOf and
   Remove and a TDictionary keyed by method pointers; TMethod(M) of a method pointer, a half of it written, and a TMethod
   made a method pointer again; FillChar and Move of the type's SizeOf at a method pointer, the field after it untouched.
   And a plain procedural type's comparers, equal by the code (two values made apart of one routine), and @V of a type
   parameter's value V in a generic's body, V's address, not the code it holds. Written for these checks. *)

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Generics.Defaults, System.Generics.Collections, System.Rtti;

type
  TMethodPointer = procedure of object;
  TNotify = procedure(Sender: TObject) of object;
  TRoutine = procedure;

  TFoo = class
    Name: string;
    constructor Create(const AName: string);
    procedure A;
    procedure B;
    procedure Notify(Sender: TObject);
  end;

  THolder = record
    Count: Integer;
    Event: TNotify;
    Guard: Int64;
  end;

  TEvents = array[0..2] of TNotify;

  TSizes = class
    class function SizeOfType<T>: Integer;
    class function AddressOf<T>(const V: T): Pointer;
  end;

constructor TFoo.Create(const AName: string);
begin
  inherited Create;
  Name := AName;
end;

procedure TFoo.A;
begin
  Writeln(Name, '.A');
end;

procedure TFoo.B;
begin
  Writeln(Name, '.B');
end;

procedure TFoo.Notify(Sender: TObject);
begin
  if Sender = nil then
    Writeln(Name, '.Notify (nil)')
  else
    Writeln(Name, '.Notify by ', Sender.ClassName);
end;

class function TSizes.SizeOfType<T>: Integer;
begin
  Result := SizeOf(T);
end;

class function TSizes.AddressOf<T>(const V: T): Pointer;
begin
  Result := @V;
end;

procedure Foo;
begin
  Writeln('Foo');
end;

procedure Bar;
begin
  Writeln('Bar');
end;

function Sign(X, Y: NativeUInt): Integer;
begin
  if X < Y then
    Result := -1
  else if X > Y then
    Result := 1
  else
    Result := 0;
end;

function SignOf(I: Integer): Integer;
begin
  if I < 0 then
    Result := -1
  else if I > 0 then
    Result := 1
  else
    Result := 0;
end;

var
  First, Second: TFoo;
  M1, M2, M3, M4, M5, P, Q: TMethodPointer;
  N1, N2: TNotify;
  E: IEqualityComparer<TMethodPointer>;
  C: IComparer<TMethodPointer>;
  List: TList<TMethodPointer>;
  Names: TDictionary<TMethodPointer, string>;
  Holder: THolder;
  X, Y: TMethod;
  Context: TRttiContext;
  Found: string;
  R1, R2, R3: TRoutine;
  RoutinesEqual: IEqualityComparer<TRoutine>;
  RoutinesCompared: IComparer<TRoutine>;
begin
  Writeln('sizes ', SizeOf(TMethodPointer), ' ', SizeOf(TNotify), ' ', SizeOf(THolder), ' ', SizeOf(TEvents), ' ', SizeOf(TMethod));
  Writeln('generic ', TSizes.SizeOfType<TMethodPointer>, ' ', TSizes.SizeOfType<TNotify>, ' ', TSizes.SizeOfType<THolder>);
  Writeln('guard at ', NativeInt(@Holder.Guard) - NativeInt(@Holder));
  Writeln('type size ', Context.GetType(TypeInfo(TMethodPointer)).TypeSize);

  First := TFoo.Create('first');
  Second := TFoo.Create('second');
  try
    M1 := First.A;
    M2 := First.A;
    M3 := M1;
    M4 := First.B;
    M5 := Second.A;
    E := TEqualityComparer<TMethodPointer>.Default;
    Writeln('equal ', E.Equals(M1, M2), ' ', E.Equals(M1, M3), ' different ', E.Equals(M1, M4), ' ', E.Equals(M1, M5));
    Writeln('hashes equal ', E.GetHashCode(M1) = E.GetHashCode(M2), ' ', E.GetHashCode(M1) = E.GetHashCode(M3),
      ' different ', E.GetHashCode(M1) <> E.GetHashCode(M4), ' ', E.GetHashCode(M1) <> E.GetHashCode(M5));
    C := TComparer<TMethodPointer>.Default;
    Writeln('compare ', C.Compare(M1, M2), ' ', C.Compare(M1, M3), ' ', C.Compare(M1, M4) <> 0, ' ', C.Compare(M1, M5) <> 0,
      ' ', C.Compare(M1, M4) = -C.Compare(M4, M1), ' ', C.Compare(M1, M5) = -C.Compare(M5, M1));
    { Of two method pointers whose objects are in one order and code in the other: the objects' order. }
    P := First.B;
    Q := Second.A;
    X := TMethod(P);
    Y := TMethod(Q);
    if Sign(NativeUInt(X.Data), NativeUInt(Y.Data)) = Sign(NativeUInt(X.Code), NativeUInt(Y.Code)) then
    begin
      P := First.A;
      Q := Second.B;
      X := TMethod(P);
      Y := TMethod(Q);
    end;
    Writeln('compared by objects first ', SignOf(C.Compare(P, Q)) = Sign(NativeUInt(X.Data), NativeUInt(Y.Data)));

    List := TList<TMethodPointer>.Create;
    try
      List.Add(M4);
      List.Add(M1);
      Writeln('index ', List.IndexOf(M2), ' ', List.IndexOf(First.B), ' ', List.IndexOf(M5));
      List.Remove(M2);
      Writeln('count ', List.Count, ', left ', E.Equals(List[0], M4));
    finally
      List.Free;
    end;
    Names := TDictionary<TMethodPointer, string>.Create;
    try
      Names.Add(M1, 'first A');
      Names.Add(M5, 'second A');
      Names.Add(M4, 'first B');
      P := Second.A;
      Names.TryGetValue(P, Found);
      Writeln('names ', Names.Count, ' ', Names[First.A], ', ', Found, ', ', Names.ContainsKey(Second.B));
    finally
      Names.Free;
    end;

    X := TMethod(M1);
    Writeln('TMethod data ', X.Data = Pointer(First), ', code alike ', X.Code = TMethod(M2).Code, ' ', X.Code = TMethod(M4).Code);
    M3 := TMethodPointer(X);
    M3;
    TMethod(M3).Data := Second;
    M3;
    TMethod(M3).Code := TMethod(M4).Code;
    M3;
    Writeln('equal after ', E.Equals(M3, Second.B));

    Holder.Count := 1;
    Holder.Event := First.Notify;
    Holder.Guard := 77;
    Holder.Event(Second);
    FillChar(Holder.Event, SizeOf(TNotify), 0);
    Writeln('filled ', Assigned(Holder.Event), ' ', Holder.Guard, ' ', Holder.Count);
    N1 := Second.Notify;
    N2 := nil;
    Move(N1, N2, SizeOf(TNotify));
    FillChar(N1, SizeOf(TNotify), 0);
    Writeln('moved ', Assigned(N1), ' ', Assigned(N2), ' ', TMethod(N2).Data = Pointer(Second));
    N2(First);

    R1 := Foo;
    R2 := Foo;
    R3 := Bar;
    RoutinesEqual := TEqualityComparer<TRoutine>.Default;
    RoutinesCompared := TComparer<TRoutine>.Default;
    Writeln('routines equal ', RoutinesEqual.Equals(R1, R2), ' different ', RoutinesEqual.Equals(R1, R3), ' hashes ',
      RoutinesEqual.GetHashCode(R1) = RoutinesEqual.GetHashCode(R2), ' compare ', RoutinesCompared.Compare(R1, R2), ' ',
      RoutinesCompared.Compare(R1, R3) <> 0);
    Writeln('generic address ', TSizes.AddressOf<TMethodPointer>(M1) <> TMethod(M1).Code, ' ',
      TSizes.AddressOf<TRoutine>(R1) <> @R1);

    M1 := nil;
    M2 := nil;
    Writeln('nil ', E.Equals(M1, M2), ' ', E.Equals(M1, M3), ' ', E.GetHashCode(M1) = E.GetHashCode(M2), ' ', C.Compare(M1, M2),
      ' ', C.Compare(M1, M3) <> 0);
  finally
    First.Free;
    Second.Free;
  end;
end.

{ The sizes are the platform's, not dcc64 37.0's: a method pointer is the platform's delegate, 8 bytes, where Delphi's is
  TMethod's 16 (TO-DO-PAS "Native Pascal: SizeOf of a Method Pointer Type Beside Its Value's Bytes"; the Language Reference,
  section 16). dcc64's lines were: sizes 16 16 32 48 16; generic 16 16 32; guard at 24; type size 16. }

(* Output:
sizes 8 8 24 24 16
generic 8 8 24
guard at 16
type size 8
equal TRUE TRUE different FALSE FALSE
hashes equal TRUE TRUE different TRUE TRUE
compare 0 0 TRUE TRUE TRUE TRUE
compared by objects first TRUE
index 1 0 -1
count 1, left TRUE
names 3 first A, second A, FALSE
TMethod data TRUE, code alike TRUE FALSE
first.A
second.A
second.B
equal after TRUE
first.Notify by TFoo
filled FALSE 77 1
moved FALSE TRUE TRUE
second.Notify by TFoo
routines equal TRUE different FALSE hashes TRUE compare 0 TRUE
generic address TRUE TRUE
nil TRUE FALSE TRUE 0 TRUE
*)
