program TypedAddresses;

(* @X typed as dcc64 37.0 types it (TO-DO-PAS "Native Pascal: {$T+} and the Type of @X", its probes): under {$T-}, the
  default, the untyped Pointer; under {$T+} ({$TYPEDADDRESS ON}) a pointer to X's type, of a variable, a record's field,
  an array's element, a var, const, value or out parameter, an object type's field, a class's field through Self, Self, an
  object's variable, a string's character, a pointer, a dynamic array's element, a typed constant and Result, while an
  untyped parameter's is Pointer; a routine's address and a procedural variable's code are typed too, which a Pointer
  takes but no procedural type, and @@F is the variable's address; @F := P of a procedural variable takes a Pointer.
  Among overloads of Pointer and PInteger, @I takes PInteger's under {$T+} and Pointer's under {$T-}, @R.D, @B and @Proc
  Pointer's; a generic routine's call makes an instance of its own for each @I under {$T+}, as for any pointer of no
  name, and shares TBox<Pointer> under {$T-}. Addr(X) is untyped under both. The switch is the one where the reading of
  @X has got to, the token after it and its parentheses, so that it can be switched for a routine, within one, within a
  statement and in a unit apart; {$POINTERMATH ON} moves the typed pointer by its target. *)

{$APPTYPE CONSOLE}

uses TypedAddressesUnit;

type
  TRec = record F: Integer; D: Double; end;
  PRec = ^TRec;
  TObj = object F: Integer; end;
  TProc = procedure;
  TFunc = function(X: Integer): Integer;
  TEvent = procedure of object;
  TArr = array[1..3] of Integer;

  TFoo = class
    FField: Integer;
    procedure M;
    procedure N;
  end;

  TBox<T> = class
    class var Count: Integer;
  end;

  TUtil = class
    class procedure Infer<T>(const X: T);
    class function Same<T>(const X: T): T;
  end;

class procedure TUtil.Infer<T>(const X: T);
begin
  Inc(TBox<T>.Count);
  Write(' ', TBox<T>.Count);
end;

class function TUtil.Same<T>(const X: T): T;
begin
  Result := X;
end;

procedure Take(P: Pointer); overload; begin Write(' Pointer'); end;
procedure Take(P: PInteger); overload; begin Write(' PInteger'); end;

procedure TakeB(P: Pointer); overload; begin Write(' Pointer'); end;
procedure TakeB(P: PByte); overload; begin Write(' PByte'); end;

procedure TakeD(P: PDouble); overload; begin Write(' PDouble'); end;
procedure TakeD(P: PInteger); overload; begin Write(' PInteger'); end;

procedure TakeR(P: TProc); overload; begin Write(' TProc'); end;
procedure TakeR(P: Pointer); overload; begin Write(' Pointer'); end;

procedure TakeI(P: PInteger); begin Write(' PInteger:', P^); end;

procedure Proc; begin WriteLn('proc'); end;

function Twice(X: Integer): Integer; begin Result := X * 2; end;

var
  I, I2: Integer;
  B: Byte;
  R: TRec;
  A: TArr;
  O: TObj;
  Foo: TFoo;
  S: string;
  P: Pointer;
  PI: PInteger;
  PB: PByte;
  Q: ^Integer;
  U: ^Integer;
  PD: PDouble;
  PR: PRec;
  PA: ^TArr;
  PS: PString;
  PC: PChar;
  PPI: ^PInteger;
  PFoo: ^TFoo;
  DA: array of Integer;
  PP: TProc;
  PPP: ^TProc;
  F: TFunc;
  E: TEvent;
  PE: ^TEvent;
  SA: array[0..3] of Integer;

procedure TFoo.M;
begin
  WriteLn('M ', FField);
end;

{$T+}

const
  TC: Integer = 11;

procedure TFoo.N;
begin
  PI := @FField;
  PI^ := 7;
  PFoo := @Self;
  WriteLn('self: ', FField, ' ', PFoo^.FField);
end;

function ResultAddress: Integer;
var
  PR: PInteger;
begin
  PR := @Result;
  PR^ := 9;
end;

procedure Places;
begin
  P := Addr(Proc);
  @PP := P;
  PP;
  @F := Addr(Twice);
  WriteLn('places: ', F(4), ' ', ResultAddress);
end;

procedure Params(var X: Integer; const Y: Integer; Z: Integer; var W; out V: Integer);
begin
  PI := @X;
  PI^ := 1;
  PI := @Y;
  WriteLn('const: ', PI^);
  PI := @Z;
  PI^ := 3;
  WriteLn('value: ', Z);
  PB := @W;
  WriteLn('untyped: ', PB^);
  PI := @V;
  PI^ := 5;
end;

procedure Typed;
var
  J, K: Integer;
begin
  I := 42;
  PI := @I;
  P := @I;
  Q := @I;
  WriteLn('simple: ', PI^, ' ', PInteger(P)^, ' ', Q^);
  R.F := 2;
  R.D := 1.5;
  PI := @R.F;
  PD := @R.D;
  PR := @R;
  WriteLn('record: ', PI^, ' ', PD^:0:1, ' ', PR^.F);
  A[2] := 9;
  PI := @A[2];
  PA := @A;
  WriteLn('array: ', PI^, ' ', PA^[2]);
  O.F := 4;
  PI := @O.F;
  WriteLn('object: ', PI^);
  Foo := TFoo.Create;
  Foo.N;
  PFoo := @Foo;
  PI := @Foo.FField;
  WriteLn('class: ', PI^, ' ', PFoo^.FField);
  S := 'abc';
  PS := @S;
  PC := @S[2];
  WriteLn('string: ', PS^, ' ', PC^);
  PI := @I;
  PPI := @PI;
  WriteLn('pointer: ', PPI^^);
  SetLength(DA, 2);
  DA[1] := 6;
  PI := @DA[1];
  WriteLn('dynamic: ', PI^);
  PI := @TC;
  WriteLn('typed constant: ', PI^);
  J := 0;
  K := 255;
  Params(J, 2, 3, K, J);
  WriteLn('var: ', J);
  P := @Proc;
  TProc(P);
  PP := Proc;
  P := @PP;
  WriteLn('code: ', P = Addr(Proc), ' ', P = @Proc);
  PPP := @PP;
  WriteLn('typed code: ', Pointer(PPP) = Addr(Proc), ' ', Pointer(PPP) = Pointer(@@PP));
  PPP := @@PP;
  PPP^;
  Foo.FField := 8;
  E := Foo.M;
  PE := @@E;
  PE^;
  PE := @E;
  WriteLn('method code: ', Pointer(PE) = @TFoo.M);
  P := @TFoo.M;
  WriteLn('routines: ', P <> nil);
  I := 5;
  (@I)^ := 6;
  R.F := 10;
  WriteLn('deref: ', (@I)^ + 1, ' ', (@R)^.F, ' ', SizeOf((@I)^), ' ', SizeOf((@R)^), ' ', I);
  with (@R)^ do WriteLn('with: ', F);
  Foo.Free;
end;

procedure TypedOverloads;
begin
  I := 3;
  Write('take:');
  Take(@I);
  Take(@R.F);
  Take(@R.D);
  Take(@B);
  Take(Addr(I));
  Take(@Proc);
  WriteLn;
  Write('takeB:');
  TakeB(@I);
  TakeB(@B);
  TakeB(Addr(B));
  WriteLn;
  Write('takeD:');
  TakeD(@I);
  TakeD(@R.D);
  WriteLn;
  Write('takeR:');
  TakeR(@Proc);
  TakeR(Proc);
  TakeR(@PP);
  TakeR(@@PP);
  WriteLn;
  Write('takeI:');
  TakeI(@I);
  TakeI(Addr(I));
  WriteLn;
  Write('infer:');
  TUtil.Infer(@I);
  TUtil.Infer(@I);
  TUtil.Infer(@I2);
  TUtil.Infer(PI);
  TUtil.Infer(P);
  TUtil.Infer(Addr(I));
  TUtil.Infer(Addr(I));
  TUtil.Infer(@Proc);
  TUtil.Infer(@Proc);
  TUtil.Infer(@PP);
  TUtil.Infer(@@PP);
  WriteLn;
  PB := Addr(I);
  P := Addr(I);
  PI := Addr(I);
  U := TUtil.Same(@I);
  WriteLn('addr: ', PI^, ' ', U^, ' ', PInteger(PB)^, ' ', PInteger(P)^);
  PP := Addr(Proc);
  PP;
end;

{$T-}

procedure Untyped;
begin
  Write('untyped take:');
  Take(@I);
  Take(@R.F);
  Take(@R.D);
  Take(@B);
  Take(Addr(I));
  Take(@Proc);
  WriteLn;
  Write('untyped takeB:');
  TakeB(@I);
  TakeB(@B);
  WriteLn;
  Write('untyped takeR:');
  TakeR(@Proc);
  TakeR(Proc);
  WriteLn;
  Write('untyped infer:');
  TUtil.Infer(@I);
  TUtil.Infer(@I);
  TUtil.Infer(@I2);
  TUtil.Infer(PI);
  TUtil.Infer(Addr(I));
  TUtil.Infer(@Proc);
  WriteLn;
  PB := @I;
  PD := @I;
  PP := @Proc;
  PP;
end;

{$T+}
procedure Switched;
begin
  Write('switched:');
  Take(@I);
  {$T-}
  Take(@I);
  {$T+}
  Take(@I);
  WriteLn;
end;
{$T-}

procedure WithinStatements;
begin
  Write('statements:');
  Take(@I);
  Take({$T+}@I{$T-});
  Take(@{$T+}I{$T-});
  {$TYPEDADDRESS ON}
  Take(@I);
  {$TYPEDADDRESS OFF}
  Take(@I);
  WriteLn;
  Write('a:');
  Take({$T+}@I);{$T-}
  Write(' b:');
  {$T+}Take(@I{$T-});
  Write(' c:');
  Take(({$T+}@I){$T-});
  Write(' d:');
  Take(@I {$T+});{$T-}
  Write(' e:');
  Take(@I); {$T+}{$T-}
  Write(' f:');
  Take(@I
  {$T+}
  );
  {$T-}
  WriteLn;
end;

begin
  Typed;
  Places;
  TypedOverloads;
  Untyped;
  Switched;
  WithinStatements;
  {$IFOPT T+} WriteLn('T+ here'); {$ELSE} WriteLn('T- here'); {$ENDIF}
  {$T+}
  {$IFOPT T+} WriteLn('T+ now'); {$ENDIF}
  {$T-}
  Write('unit:');
  UnitTake(I);
  WriteLn;
  SA[0] := 10;
  SA[1] := 11;
  SA[2] := 12;
  {$POINTERMATH ON}
  {$T+}
  WriteLn('math: ', (@SA[0] + 1)^, ' ', (@SA[0])[2]);
  {$T-}
  {$POINTERMATH OFF}
end.

(* Output:
simple: 42 42 42
record: 2 1.5 2
array: 9 9
object: 4
self: 7 7
class: 7 7
string: abc b
pointer: 42
dynamic: 6
typed constant: 11
const: 2
value: 3
untyped: 255
var: 5
proc
code: TRUE TRUE
typed code: TRUE FALSE
proc
M 8
method code: TRUE
routines: TRUE
deref: 7 10 4 16 6
with: 10
proc
places: 8 9
take: PInteger PInteger Pointer Pointer Pointer Pointer
takeB: Pointer PByte Pointer
takeD: PInteger PDouble
takeR: Pointer TProc Pointer Pointer
takeI: PInteger:3 PInteger:3
infer: 1 1 1 1 1 2 3 1 1 1 1
addr: 3 3 3 3
proc
untyped take: Pointer Pointer Pointer Pointer Pointer Pointer
untyped takeB: Pointer Pointer
untyped takeR: Pointer TProc
untyped infer: 4 5 6 2 7 8
proc
switched: PInteger Pointer PInteger
statements: Pointer Pointer Pointer PInteger Pointer
a: PInteger b: Pointer c: Pointer d: PInteger e: Pointer f: PInteger
T- here
T+ now
unit: PInteger Pointer
math: 11 12
*)
