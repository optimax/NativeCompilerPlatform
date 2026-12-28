program LocalRecordMembers;

{ Members a local record or a record of no name may not have, as dcc64 37.0 reports them (TO-DO-PAS "Native Pascal: E2433,
  E2434 and E2435 in Local and Anonymous Records"): a method E2433, a property E2434, a class method, class var or class
  property E2435, the first of these alone in each record, a constant section E2437 and a type section E2436 each time;
  the members are declared all the same, and the methods' E2065 name a record of no name as E2010 names it (':2.M',
  ':TG.:1.M', a routine's ':1.AM'), at the end of the routine that declares the record (TO-DO-PAS "Native Pascal: E2065
  for an Anonymous Record's and a Local Class's Methods"). A field, a var section, a visibility section and a variant
  part are taken. }

{$APPTYPE CONSOLE}
{$HINTS OFF}

type
  TG = record
    F: record
      X: Integer;
      procedure M;
    end;
  end;
  TC = class
    procedure CM;
  end;

var
  RMethods: record
    X: Integer;
    procedure M;
    function F: Integer;
    property P: Integer read X;
    class var CV: Integer;
    constructor Create(I: Integer);
  end;
  RProperty: record
    X: Integer;
    property P: Integer read X write X;
    procedure M;
  end;
  RClassVar: record
    X: Integer;
    class var CV: Integer;
    property P: Integer read X;
  end;
  RClassMethod: record
    class procedure CM; static;
    procedure M;
  end;
  RSections: record
    X: Integer;
  const
    K = 1;
    procedure M;
  type
    T = Integer;
  const
    K2 = 2;
  end;
  RTaken: record
    X: Integer;
  var
    Y: Integer;
  private
    Z: Integer;
  public
    case Integer of
      0: (A: Integer);
      1: (B: Byte);
  end;

procedure P;
type
  TLR = record
    X: Integer;
    procedure M;
    property PX: Integer read X write X;
    class var CV: Integer;
  end;
  TLC = record
    class var CV: Integer;
  type
    TN = Integer;
  end;
var
  L: record
    procedure AM;
  end;
  L2: record
    X: Integer;
    property PP: Integer read X;
  end;
begin
end;

procedure TC.CM;
type
  TMR = record
    procedure MM;
  end;
begin
end;

begin
end.
