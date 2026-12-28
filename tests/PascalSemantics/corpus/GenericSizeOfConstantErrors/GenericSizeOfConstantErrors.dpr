program GenericSizeOfConstantErrors;
{ A set constant of a true constant of SizeOf of a type parameter in a generic body (SS = [K]), E2001, then X in SS E2015,
  its other uses taken; SizeOf of a type of its own name made of a type parameter (PT = ^T) no constant, E2026 in a true
  constant; a set constant of such constants named through closed instances, of Int64s (TO-DO-PAS "Native Pascal: A
  Generic Body's SizeOf(T) Constant in a Typed Constant and Through a Closed Instance, as dcc64"). Its diagnostics are
  dcc64's lines. }

type
  TBox<T> = record
    V: T;
    const RS = SizeOf(T);
    procedure Sets;
    procedure Sized;
  end;

procedure TBox<T>.Sets;
const
  K = SizeOf(T);
  SS = [K];
  S2 = [1, K];
var
  I: Integer;
  B: Boolean;
  Str: string;
begin
  B := 4 in SS;
  Str := SS;
  Str := S2;
  Str := K;
  I := S2 + 1;
  B := SS = [1];
  I := SS + 1;
  WriteLn(SS);
  B := SS;
  B := 1 in S2;
  B := not (2 in SS);
  WriteLn(B, I);
end;

procedure TBox<T>.Sized;
type
  PT = ^T;
const
  P = SizeOf(PT);
  Q = SizeOf(PT) + 1;
begin
  WriteLn(P, Q);
end;

const
  SC = [TBox<Byte>.RS, TBox<Integer>.RS];

var
  BI: TBox<Integer>;
begin
  BI.Sets;
  BI.Sized;
end.
