program GenericTypedConstantErrors;
{ Typed constants of a generic body refused as dcc64 37.0 refuses them (TO-DO-PAS "Native Pascal: A Generic Body's Typed
  Constants Per Instance, as dcc64"): a value each instance gives (SizeOf(T), a true constant of it) to a type that does not
  take an Int64, E2010; in a set, E2001; another typed constant's value, of a type the constant's takes, E2026, of one it does
  not, E2010 before it, where outside generic bodies both are E2026; a bracketed list with elements given to a dynamic array,
  E2026 once for the constant, [] and nil taken; SizeOf of an array of T declared in the body where a constant is wanted,
  E2026. Its diagnostics are dcc64's lines. }

type
  TPt = record
    X, Y: Integer;
  end;

  TInts = array of Integer;

  TBox<T> = record
    V: T;
    procedure Sized;
    procedure Others;
    procedure Lists;
    procedure Arrays;
  end;

  TCls<T> = class
    procedure Lists;
  end;

procedure TBox<T>.Sized;
const
  K = SizeOf(T);
  TC: Integer = SizeOf(T);
  TS: string = SizeOf(T);
  TCh: Char = SizeOf(T);
  TP: Pointer = SizeOf(T);
  TSet: set of Byte = [SizeOf(T)];
  TB: Boolean = K;
  TE: Extended = K;
  TR: TPt = (X: K; Y: TS);
begin
  WriteLn(TC, TS, TCh, TB, TE:0:1, TR.X);
end;

procedure TBox<T>.Others;
const
  TS: string = 'a';
  TI: Integer = 1;
  TR: TPt = (X: 1; Y: TS);
  TN: Integer = TS;
  TM: Integer = TI;
  TQ: TPt = (X: SizeOf(T); Y: TI);
  TW: TPt = (X: TS; Y: SizeOf(T));
begin
  WriteLn(TR.X, TN, TM, TQ.X, TW.X);
end;

procedure TBox<T>.Lists;
const
  D1: TArray<Integer> = [];
  D3: TArray<string> = ['a'];
  D4: TInts = [1, 2];
  D5: TArray<Integer> = nil;
  D6: array of Integer = [3];
  S1: array[0..1] of TArray<Integer> = ([1], [2]);
  R1: TArray<TArray<Integer>> = [[1]];
begin
  WriteLn(Length(D1), Length(D3), Length(D4), Length(D5), Length(D6), Length(S1[0]), Length(R1));
end;

procedure TBox<T>.Arrays;
type
  AT = array[0..1] of T;
const
  K = SizeOf(AT);
  TC: Integer = SizeOf(AT);
var
  A: array[0..SizeOf(AT)] of Byte;
begin
  WriteLn(K, TC, Length(A));
end;

procedure TCls<T>.Lists;
const
  D1: TArray<Integer> = [5];
begin
  WriteLn(Length(D1));
end;

const
  OS: string = 'a';
  OI: Integer = 1;
  OR1: TPt = (X: 1; Y: OS);
  ON: Integer = OS;
  OD: TArray<Integer> = [1, 2];

var
  B: TBox<Integer>;
begin
  B.Sized;
  B.Others;
  B.Lists;
  B.Arrays;
  TCls<Integer>.Create.Lists;
  WriteLn(OR1.X, ON, Length(OD));
end.
