program RoutineAddressMethods;
{ A TMethod whose code is a routine's address, given through a Pointer (P := @Routine; M.Code := P) or directly
  (M.Code := @Routine), called through a method pointer made of it (TO-DO-PAS "Native Pascal: A TMethod's Code Given a
  Routine's Address Through a Pointer"), as dcc64 37.0 calls it: the routine takes the object first, and its other
  parameters as a method passes them, records of 8, 12 and 3 bytes and of a Double by value and const, Native Pascal
  interfaces, method pointers, variants and records holding a string by value and const, const [Ref] parameters of an
  Integer, a record and a managed record, and results of a record of 8 bytes, an Integer and a Double; the same pointer
  called as a plain procedural type; a TMethod read back from the method pointer (TMethod(E).Code, @E) giving the
  routine's address again; an exception raised in the routine handled by the caller; a published event written and read
  by System.TypInfo's SetMethodProp and GetMethodProp; a method's code beside; a unit's routine whose address the unit
  takes (built against the unit's .nlib too). }
uses
  System.SysUtils, System.Classes, System.TypInfo, RoutineAddressMethodsUnit;

type
  TRec8 = record A, B: Integer; end;
  TRec12 = record A, B, C: Integer; end;
  TRec3 = record A, B, C: Byte; end;
  TDbl = record D: Double; end;
  TPair = record S: string; N: Integer; end;
  IName = interface
    ['{6E0C34B1-5D2A-4C3E-9B8F-1A2B3C4D5E70}']
    function Name: string;
  end;
  TNamed = class(TInterfacedObject, IName)
    FName: string;
    constructor Create(const AName: string);
    destructor Destroy; override;
    function Name: string;
  end;
  TOwner = class
    Tag: Integer;
    procedure Click(Sender: TObject);
  end;

  TRecEvent = procedure(R8: TRec8; R12: TRec12; R3: TRec3; const C12: TRec12; D: TDbl) of object;
  TRecProc = procedure(Self: TOwner; R8: TRec8; R12: TRec12; R3: TRec3; const C12: TRec12; D: TDbl);
  TIntfEvent = procedure(I: IName; const J: IName) of object;
  TMethEvent = procedure(E: TNotifyEvent; const F: TNotifyEvent) of object;
  TVarEvent = procedure(V: Variant; const W: Variant) of object;
  TRefEvent = procedure(const [Ref] N: Integer; const [Ref] R: TRec8; [Ref] const P: TPair) of object;
  TPairEvent = procedure(P: TPair; const Q: TPair) of object;
  TRaiseEvent = procedure(R: TRec12) of object;
  TRec8Fn = function(X: Integer): TRec8 of object;
  TIntFn = function(X: Integer): Integer of object;
  TDblFn = function(X: Double): Double of object;

  TSource = class(TPersistent)
  private
    FOnRecs: TRecEvent;
  published
    property OnRecs: TRecEvent read FOnRecs write FOnRecs;
  end;

constructor TNamed.Create(const AName: string);
begin
  FName := AName;
end;

destructor TNamed.Destroy;
begin
  WriteLn('    freed ', FName);
  inherited;
end;

function TNamed.Name: string;
begin
  Result := FName;
end;

procedure TOwner.Click(Sender: TObject);
begin
  WriteLn('    click ', Tag, ' ', Sender <> nil);
end;

procedure OnRecs(Self: TOwner; R8: TRec8; R12: TRec12; R3: TRec3; const C12: TRec12; D: TDbl);
begin
  WriteLn('  recs ', Self.Tag, ' ', R8.A, ' ', R8.B, ' ', R12.A, ' ', R12.B, ' ', R12.C, ' ', R3.A, ' ', R3.B, ' ', R3.C,
    ' ', C12.A, ' ', C12.C, ' ', D.D:0:2);
  R12.A := 99;
end;

procedure OnIntfs(Self: TOwner; I: IName; const J: IName);
begin
  WriteLn('  intfs ', Self.Tag, ' ', I.Name, ' ', J.Name);
  I := nil;
end;

procedure OnMeths(Self: TOwner; E: TNotifyEvent; const F: TNotifyEvent);
begin
  WriteLn('  meths ', Self.Tag, ' ', Assigned(E), ' ', Assigned(F));
  E(nil);
  F(Self);
end;

procedure OnVars(Self: TOwner; V: Variant; const W: Variant);
begin
  WriteLn('  vars ', Self.Tag, ' ', V, ' ', W);
  V := 'changed';
end;

procedure OnRefs(Self: TOwner; const [Ref] N: Integer; const [Ref] R: TRec8; [Ref] const P: TPair);
begin
  WriteLn('  refs ', Self.Tag, ' ', N, ' ', R.A, ' ', R.B, ' ', P.S, ' ', P.N);
end;

procedure OnPairs(Self: TOwner; P: TPair; const Q: TPair);
begin
  WriteLn('  pairs ', Self.Tag, ' ', P.S, ' ', P.N, ' ', Q.S, ' ', Q.N);
  P.S := 'local';
end;

procedure OnRaise(Self: TOwner; R: TRec12);
begin
  raise Exception.CreateFmt('raised %d %d', [Self.Tag, R.B]);
end;

function Rec8Of(Self: TOwner; X: Integer): TRec8;
begin
  Result.A := X + Self.Tag;
  Result.B := X * 2;
end;

function IntOf(Self: TOwner; X: Integer): Integer;
begin
  Result := X + Self.Tag;
end;

function DblOf(Self: TOwner; X: Double): Double;
begin
  Result := X * 2 + Self.Tag;
end;

var
  Owner: TOwner;
  P, Q: Pointer;
  M, M2: TMethod;
  R8: TRec8;
  R12: TRec12;
  R3: TRec3;
  D: TDbl;
  I, J: IName;
  V: Variant;
  N: Integer;
  Pair: TPair;
  RE: TRecEvent;
  NE: TNotifyEvent;
  Res8: TRec8;
  Source: TSource;
  Span: TSpan;
  Scaled: Int64;

begin
  Owner := TOwner.Create;
  Owner.Tag := 7;
  M.Data := Owner;
  R8.A := 1; R8.B := 2;
  R12.A := 3; R12.B := 4; R12.C := 5;
  R3.A := 6; R3.B := 7; R3.C := 8;
  D.D := 2.5;

  WriteLn('records:');
  P := @OnRecs;
  M.Code := P;
  RE := TRecEvent(M);
  RE(R8, R12, R3, R12, D);
  TRecEvent(M)(R8, R12, R3, R12, D);
  WriteLn('  after ', R12.A);
  M.Code := @OnRecs;
  TRecEvent(M)(R8, R12, R3, R12, D);
  Q := @RE;
  WriteLn('  same ', TMethod(RE).Code = P, ' ', Q = P, ' ', TMethod(RE).Code = @OnRecs, ' ', TMethod(RE).Data = Pointer(Owner));
  M2 := TMethod(RE);
  TRecEvent(M2)(R8, R12, R3, R12, D);
  TRecProc(P)(Owner, R8, R12, R3, R12, D);

  WriteLn('interfaces:');
  P := @OnIntfs;
  M.Code := P;
  I := TNamed.Create('one');
  J := TNamed.Create('two');
  TIntfEvent(M)(I, J);
  WriteLn('  kept ', I.Name, ' ', J.Name);
  I := nil;
  J := nil;

  WriteLn('method pointers:');
  P := @OnMeths;
  M.Code := P;
  TMethEvent(M)(Owner.Click, Owner.Click);

  WriteLn('variants:');
  P := @OnVars;
  M.Code := P;
  V := 42;
  TVarEvent(M)(V, 'text');
  WriteLn('  kept ', V);

  WriteLn('[Ref]:');
  P := @OnRefs;
  M.Code := P;
  N := 11;
  Pair.S := 'pair';
  Pair.N := 12;
  TRefEvent(M)(N, R8, Pair);

  WriteLn('managed records:');
  P := @OnPairs;
  M.Code := P;
  TPairEvent(M)(Pair, Pair);
  WriteLn('  kept ', Pair.S);

  WriteLn('results:');
  P := @Rec8Of;
  M.Code := P;
  Res8 := TRec8Fn(M)(10);
  WriteLn('  rec8 ', Res8.A, ' ', Res8.B);
  P := @IntOf;
  M.Code := P;
  WriteLn('  int ', TIntFn(M)(10));
  P := @DblOf;
  M.Code := P;
  WriteLn('  dbl ', TDblFn(M)(1.25):0:2);

  WriteLn('exceptions:');
  P := @OnRaise;
  M.Code := P;
  try
    TRaiseEvent(M)(R12);
    WriteLn('  not raised');
  except
    on E: Exception do
      WriteLn('  caught ', E.Message);
  end;

  WriteLn('events:');
  Source := TSource.Create;
  M.Code := @OnRecs;
  SetMethodProp(Source, 'OnRecs', M);
  Source.OnRecs(R8, R12, R3, R12, D);
  M2 := GetMethodProp(Source, 'OnRecs');
  WriteLn('  read ', M2.Code = @OnRecs, ' ', M2.Data = Pointer(Owner));
  Source.Free;

  WriteLn('methods:');
  NE := Owner.Click;
  M2 := TMethod(NE);
  TNotifyEvent(M2)(Owner);
  WriteLn('  code ', M2.Code = @TOwner.Click);

  WriteLn('units:');
  Span.First := 2;
  Span.Last := 10;
  Span.Step := 2;
  M.Code := SpanHandler;
  Scaled := TSpanEvent(M)(Span, 1.5);
  WriteLn('  -> ', Scaled);

  Owner.Free;
end.

(* Libraries: RoutineAddressMethodsUnit *)

(* Output:
records:
  recs 7 1 2 3 4 5 6 7 8 3 5 2.50
  recs 7 1 2 3 4 5 6 7 8 3 5 2.50
  after 3
  recs 7 1 2 3 4 5 6 7 8 3 5 2.50
  same TRUE TRUE TRUE TRUE
  recs 7 1 2 3 4 5 6 7 8 3 5 2.50
  recs 7 1 2 3 4 5 6 7 8 3 5 2.50
interfaces:
  intfs 7 one two
  kept one two
    freed one
    freed two
method pointers:
  meths 7 TRUE TRUE
    click 7 FALSE
    click 7 TRUE
variants:
  vars 7 42 text
  kept 42
[Ref]:
  refs 7 11 1 2 pair 12
managed records:
  pairs 7 pair 12 pair 12
  kept pair
results:
  rec8 17 20
  int 17
  dbl 9.50
exceptions:
  caught raised 7 4
events:
  recs 7 1 2 3 4 5 6 7 8 3 5 2.50
  read TRUE TRUE
methods:
    click 7 TRUE
  code TRUE
units:
  span TOwner 2..10 by 2 x1.5
  -> 12
*)
