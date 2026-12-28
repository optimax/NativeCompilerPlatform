program ObjectConstructorErrors;

{ An old-style object type's constructor's value and Fail as dcc64 37.0 reports them (TO-DO-PAS "Native Pascal: An Object
  Constructor's Call as a Value and Fail"): Fail outside an object type's constructor, in a routine nested in one too, E2078;
  Fail with arguments E2066; Fail as a condition E2012; a constructor's call a Pointer, which a Boolean and an Integer do not
  take (E2010) and a condition does not (E2012), and which an untyped pointer's and a typed pointer's variable take. }

{$APPTYPE CONSOLE}

type
  TBase = object
    X: Integer;
    constructor Init;
    constructor Nested;
    procedure M;
  end;

  TCls = class
    constructor Create;
  end;

  TRec = record
    A: Integer;
    constructor Create(AA: Integer);
  end;

constructor TBase.Init;
begin
  if X < 0 then Fail(1);
  if Fail then;
  Fail;
end;

constructor TBase.Nested;
  procedure Inner;
  begin
    Fail;
  end;
begin
  Inner;
end;

procedure TBase.M;
begin
  Fail;
end;

constructor TCls.Create;
begin
  Fail;
end;

constructor TRec.Create(AA: Integer);
begin
  A := AA;
  Fail;
end;

procedure Plain;
begin
  Fail;
end;

var
  B: TBase;
  Bo: Boolean;
  I: Integer;
  P: Pointer;
  PI: PInteger;
begin
  Bo := B.Init;
  I := B.Init;
  if B.Init then;
  P := B.Init;
  PI := B.Init;
  Fail;
  Writeln(Bo, I, P <> nil, PI <> nil);
end.
