{ Included's declarations: a record, a typed constant and routines; more from IncludedMore.inc, found beside this file. }
type
  TIncludedPoint = record
    X, Y: Integer;
  end;

const
  IncludedOrigin: TIncludedPoint = (X: 0; Y: 0);

function Describe(const P: TIncludedPoint): string;
function Scaled(const P: TIncludedPoint; Factor: Integer): TIncludedPoint;

{$I IncludedMore.inc}
