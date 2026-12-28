{ IncludedGeneric's declarations: a generic record and routine, and a routine. }
type
  TIncludedPair<T> = record
    A, B: T;
  end;

function Pick<T>(const A, B: T; Second: Boolean): T;
function Count: Integer;
