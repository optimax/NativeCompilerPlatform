program HintsRefused;
{ Hint directives where dcc64 37.0 refuses them (TO-DO-PAS "Native Pascal: Hint Directives Where dcc64 Refuses Them"), on
  its lines and with its codes. A property takes no hint: before its semicolon "';' expected but identifier 'deprecated'
  found", after it E2169, the hint then a field's name, its reading going on as for names without their colon ("Type
  expected" at a property or the end after it, "',' or ':' expected" at read), in a class, a record and an object type.
  A method's hint after abstract is not taken (E2169, TO-DO-PAS "Native Pascal: Class Method Directives Taken Only in
  dcc64's Order"). deprecated at the end of a class, an object type or an interface one of whose methods, fields or
  constants is deprecated is E1030 'DEPRECATED'; not after a nested type's deprecated nor at a record's end. library
  right after a routine's heading outside types is "Declaration expected but 'LIBRARY' found". Written for these checks. }

{$APPTYPE CONSOLE}

type
  TA = class
    F: Integer;
    property P: Integer read F; deprecated;
    property Q: Integer read F;
  end;

  TB = class
    F: Integer;
    property P: Integer read F deprecated;
    property Q: Integer read F;
  end;

  TR = record
    F: Integer;
    property P: Integer read F; platform;
    G: Integer;
  end;

  TObj = object
    F: Integer;
    property P: Integer read F experimental;
  end;

  TM = class
    procedure M5; virtual; abstract; deprecated;
    X: Integer;
  end;

  TD = class
    procedure M; deprecated;
  end deprecated;

  TE = class
    F: Integer deprecated;
  end deprecated;

  TF = class
    const C = 1 deprecated;
  end platform deprecated;

  TG = class
    type TT = Integer deprecated;
  end deprecated;

  TH = record
    procedure M; deprecated;
  end deprecated;

  IA = interface
    procedure M; deprecated;
  end deprecated;

  TO3 = object
    procedure M; deprecated;
  end deprecated;

procedure TD.M; begin end;
procedure TH.M; begin end;
procedure TO3.M; begin end;

procedure RL; library;
begin end;

procedure RM;
  library;
  deprecated;
begin end;

begin
end.
