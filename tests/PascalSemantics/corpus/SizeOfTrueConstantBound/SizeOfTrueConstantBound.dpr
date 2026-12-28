program SizeOfTrueConstantBound;
{ A true constant of SizeOf of a type parameter in a generic body as an array's bound, where dcc64 37.0 needs a constant
  of the generic body itself: E2026 (TO-DO-PAS "Native Pascal: SizeOf(T) in a True Constant Inside a Generic Body, as
  dcc64"). Its diagnostics are dcc64's lines. }

type
  TBox<T> = record
    V: T;
    procedure Bound;
  end;

procedure TBox<T>.Bound;
const
  K = SizeOf(T);
var
  A: array[0..K - 1] of Byte;
begin
  WriteLn(Length(A));
end;

var
  BI: TBox<Integer>;
begin
  BI.Bound;
end.
