program AtomicArgumentErrors;
{ The atomic routines' arguments of types they do not take, as dcc64 37.0 reports them (TO-DO-PAS "Native Pascal:
  AtomicCmpExchange of a Type Parameter and of 8- and 16-bit Integers"): a target or a value of a type parameter (of no
  constraint and of the class constraint), a Boolean, a character, an enumeration, a real, a Currency, and a pointer
  incremented, E2008 at the token after each such argument, which the flood control leaves one of on a line where they are
  close (AtomicExchange(Bo, True)) and gives each of on lines of their own; integers of every size and pointers' exchanges
  taken. AtomicCmpExchange's fourth argument, a value given before it too, nothing hinted or warned of. }

{$APPTYPE CONSOLE}

type
  TAt<T> = class
    class function Cmp(var Target: T; Value, Comparand: T): T;
    class function Xchg(var Target: T; Value: T): T;
    class function IncN(var Target: T; N: T): T;
    class function Dec1(var Target: T): T;
  end;

  TCl<T: class> = class
    class function Cmp(var Target: T; Value, Comparand: T): T;
  end;

  TEnum = (eA, eB, eC);

class function TAt<T>.Cmp(var Target: T; Value, Comparand: T): T;
begin
  Result := AtomicCmpExchange(Target, Value, Comparand);
end;

class function TAt<T>.Xchg(var Target: T; Value: T): T;
begin
  Result := AtomicExchange(Target, Value);
end;

class function TAt<T>.IncN(var Target: T; N: T): T;
begin
  Result := AtomicIncrement(Target, N);
end;

class function TAt<T>.Dec1(var Target: T): T;
begin
  Result := AtomicDecrement(Target);
end;

class function TCl<T>.Cmp(var Target: T; Value, Comparand: T): T;
begin
  Result := AtomicCmpExchange(Target, Value, Comparand);
end;

procedure Refused;
var
  Bo: Boolean;
  C: Char;
  AC: AnsiChar;
  E: TEnum;
  Sg: Single;
  D: Double;
  Cu: Currency;
  P: Pointer;
  PI: PInteger;
  I: Integer;
begin
  Bo := False;
  C := 'a';
  AC := 'a';
  E := eA;
  Sg := 1.5;
  D := 1.5;
  Cu := 1;
  P := nil;
  PI := nil;
  I := 0;
  Bo := AtomicExchange(Bo, True);
  Bo := AtomicCmpExchange(Bo, False, True);
  C := AtomicExchange(C, 'b');
  AC := AtomicCmpExchange(AC, 'z', 'a');
  E := AtomicExchange(E, eC);
  Sg := AtomicExchange(Sg, 2.5);
  D := AtomicCmpExchange(D, 2.5, 1.5);
  Cu := AtomicExchange(Cu, 1);
  D := AtomicIncrement(
    D,
    1);
  PI := AtomicIncrement(PI);
  P := AtomicIncrement(
    P);
  Bo := AtomicCmpExchange(
    Bo,
    False,
    True);
  I := AtomicCmpExchange(
    I,
    Bo,
    True);
  I := AtomicExchange(
    I,
    D);
  Bo := AtomicCmpExchange(Bo
    , False
    , True
    );
  Bo := AtomicExchange(Bo, True
    );
  Bo := AtomicExchange(Bo,
    True);
  WriteLn(Bo, C, AC, Ord(E), Sg, D, Cu, I, P = PI);
end;

procedure Taken;
var
  B: Byte;
  SI: ShortInt;
  W: Word;
  SM: SmallInt;
  I: Integer;
  L: Int64;
  NU: NativeUInt;
  P, R: Pointer;
  PI: PInteger;
  Ok: Boolean;
begin
  B := 1;
  SI := 1;
  W := 1;
  SM := 1;
  I := 1;
  L := 1;
  NU := 1;
  P := nil;
  PI := nil;
  Ok := True;
  AtomicIncrement(B);
  AtomicDecrement(SI, 2);
  AtomicExchange(W, 3);
  AtomicCmpExchange(SM, 4, 1, Ok);
  AtomicIncrement(L, I);
  AtomicIncrement(NU);
  R := AtomicExchange(P, nil);
  PI := AtomicCmpExchange(PI, nil, nil);
  WriteLn(B, SI, W, SM, L, NU, R = nil, PI = nil);
  if AtomicCmpExchange(I, 9, 6, Ok) = 5 then
    WriteLn(Ok);
end;

begin
  Refused;
  Taken;
end.
