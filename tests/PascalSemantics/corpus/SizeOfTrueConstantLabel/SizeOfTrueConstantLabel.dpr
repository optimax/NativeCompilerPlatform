program SizeOfTrueConstantLabel;
{ A true constant of SizeOf of a type parameter in a generic body as a case label, where dcc64 37.0 needs a constant of
  the generic body itself, and constants of SizeOf of a type made of a type parameter, of Self and of TArray<T>, which
  dcc64 takes as no constant: E2026 for each (TO-DO-PAS "Native Pascal: SizeOf(T) in a True Constant Inside a Generic
  Body, as dcc64"). Its diagnostics are dcc64's lines. }

type
  TDuo<U> = record
    A, B: U;
  end;

  TBox<T> = record
    V: T;
    procedure Labels(N: Integer);
    procedure Made;
  end;

procedure TBox<T>.Labels(N: Integer);
const
  K = SizeOf(T);
begin
  case N of
    1: WriteLn('one');
    K: WriteLn('K');
  end;
end;

procedure TBox<T>.Made;
const
  D = SizeOf(TDuo<T>);
  S = SizeOf(Self);
  B = SizeOf(TBox<T>);
  A = SizeOf(TArray<T>);
begin
  WriteLn(D, S, B, A);
end;

var
  BI: TBox<Integer>;
begin
  BI.Labels(4);
  BI.Made;
end.
