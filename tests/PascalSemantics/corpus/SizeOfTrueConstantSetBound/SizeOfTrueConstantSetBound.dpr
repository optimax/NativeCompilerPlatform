program SizeOfTrueConstantSetBound;
{ A true constant of SizeOf of a type parameter in a generic body as a set's bound, where dcc64 37.0 needs a constant of
  the generic body itself: E2026 (TO-DO-PAS "Native Pascal: SizeOf(T) in a True Constant Inside a Generic Body, as
  dcc64"). Its diagnostics are dcc64's lines. }

type
  TBox<T> = record
    V: T;
    procedure Sets;
  end;

procedure TBox<T>.Sets;
const
  K = SizeOf(T);
var
  S: set of 0..K;
begin
  S := [];
  WriteLn(0 in S);
end;

var
  BI: TBox<Integer>;
begin
  BI.Sets;
end.
