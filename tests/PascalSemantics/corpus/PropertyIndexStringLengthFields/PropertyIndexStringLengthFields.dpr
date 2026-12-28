program PropertyIndexStringLengthFields;

{$APPTYPE CONSOLE}

{ A property's index parameter of string[N] (TO-DO-PAS "Native Pascal: A Property's Index Parameter of string[N] Read On
  as dcc64", its probes), each on dcc64 37.0's line, the members after it read as dcc64 reads them: the property ended at
  its type's name (E2128), the type's name, its read and its reader's name read as fields' names, a procedure declared
  after them their type (E2070, the procedure no method, its implementation E2003); string[N: Integer] a parameter N; a
  second parameter after the bracket a field (N: Integer, "';' expected" at the bracket after it), the specifiers' words
  and the next property's names among fields' names; the getters unsatisfied (E2065). }

type
  TF = class
    function GetP(S: ShortString): Integer;
    property P[S: string[5]]: Integer read GetP;
    procedure Foo;
  end;

  TG = class
    function GetP(S: ShortString; N: Integer): Integer;
    property P[S: string[N: Integer]]: Integer read GetP;
  end;

  TH = class
  private
    function GetP(S: ShortString; N: Integer): Integer;
    procedure SetP(S: ShortString; N: Integer; V: Integer);
  public
    property P[S: string[5]; N: Integer]: Integer read GetP write SetP; default;
    property Q: Integer read FQ;
    FQ: Integer;
  end;

procedure TF.Foo;
begin
end;

function TF.GetP(S: ShortString): Integer;
begin
  Result := 3;
end;

begin
end.
