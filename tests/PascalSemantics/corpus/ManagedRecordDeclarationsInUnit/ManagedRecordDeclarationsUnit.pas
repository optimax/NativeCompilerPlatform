unit ManagedRecordDeclarationsUnit;

{ A custom managed record's typed constant, variable given a value, variable declared absolute and thread variable in
  each part of a unit (TO-DO-PAS "Native Pascal: E2635, E2632, E2653 and E2634 for a Custom Managed Record's Typed
  Constant, Initialized, Thread and Absolute Variables, as dcc64"). }

interface

type
  TU = record
    V: Integer;
    class operator Initialize(out R: TU);
  end;
  THU = record
    N: Integer;
    U: TU;
  end;

const
  UK: TU = (V: 1);

var
  UV: TU = (V: 1);
  UB: TU;
  UX: TU absolute UB;

threadvar
  UT: TU;

implementation

const
  IK: THU = (N: 1; U: (V: 1));

var
  IV: array[0..1] of TU = ((V: 1), (V: 2));
  IB: THU;
  IX: THU absolute IB;

threadvar
  IT: array[0..1] of THU;
  IZ: Integer = 1;

class operator TU.Initialize(out R: TU);
begin
  R.V := 0;
end;

procedure Local;
const
  LK: TU = (V: 1);
var
  LB: TU;
  LX: TU absolute LB;
begin
end;

initialization
  Local;
end.
