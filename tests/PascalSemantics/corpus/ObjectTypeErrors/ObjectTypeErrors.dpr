program ObjectTypeErrors;
{ Old-style object types' errors, on dcc64 37.0's lines and with its codes (TO-DO-PAS "Native Pascal: Old-Style object
  Types"): an ancestor that is no object type (E2019), a published section (E2184), a class descending from an object
  type and a class reference of one (E2021); a method named through an object type outside the methods of that type and
  its descendants, of a static, a virtual, a class method and a constructor, and inherited outside methods (E2075), which
  its descendants' methods may do; a constructor called on Self in a method (E2382); is and as (E2015), an operator
  beside an object (E2008); TypeOf of an object type without a table of virtual methods (E2082) and of an Integer
  (E2019); New and Dispose of a call that is no constructor's or destructor's (E2079, E2080); a descendant's variable
  given an ancestor's value (E2010); an object indexed by its default property, which only its name takes (E2016).
  Written for these checks. }

{$APPTYPE CONSOLE}

type
  PObj = ^TObj;
  TObj = object
    X: Integer;
    constructor Init;
    destructor Done; virtual;
    procedure M;
    procedure V; virtual;
    class procedure C;
  end;

  TDer = object(TObj)
    procedure V; virtual;
    procedure Test;
    procedure Again;
  end;

  TPlain = object
    A: Integer;
    procedure P;
  end;

  TIndexed = object
    function Get(I: Integer): Integer;
    property Items[I: Integer]: Integer read Get; default;
  end;

  TFromClass = object(TObject)
  end;

  TPub = object
  published
    Y: Integer;
  end;

  TClassFromObject = class(TObj)
  end;

  TObjClass = class of TObj;

constructor TObj.Init;
begin
end;

destructor TObj.Done;
begin
end;

procedure TObj.M;
begin
end;

procedure TObj.V;
begin
end;

class procedure TObj.C;
begin
end;

procedure TDer.V;
begin
end;

procedure TDer.Test;
begin
  TObj.M;
  TObj.V;
  TObj.Init;
  TDer.M;
  inherited V;
end;

procedure TDer.Again;
begin
  Init;
  Self.Init;
end;

procedure TPlain.P;
begin
  TObj.M;
end;

function TIndexed.Get(I: Integer): Integer;
begin
  Result := I;
end;

var
  O: TObj;
  D: TDer;
  PL: TPlain;
  P: PObj;
  Ptr: Pointer;
  I: Integer;
  B: Boolean;
  IX: TIndexed;
begin
  TObj.M;
  TObj.V;
  TObj.Init;
  TObj.C;
  TPlain.P;
  inherited M;
  B := D is TObj;
  (D as TObj).M;
  B := O = D;
  B := O <> nil;
  I := O + 1;
  Ptr := TypeOf(PL);
  Ptr := TypeOf(TPlain);
  Ptr := TypeOf(I);
  New(P, M);
  Dispose(P, M);
  New(P, Done);
  Dispose(P, Init);
  D := O;
  with D do Init;
  I := IX[1];
  I := IX.Items[1];
end.
