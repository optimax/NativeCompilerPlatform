program AttributeErrorOrder;

{ Attributes' errors among the others in the source's order (TO-DO-PAS "Native Pascal: Attributes' Errors in Source
  Order"), as dcc64 37.0 reports them: an attribute is bound where it is, before the declaration it is on: a type's, its
  fields', methods', properties', a record's variant's fields', an enumeration's values', a constant's, a variable's, a
  routine's and its parameters', each before the errors that follow it; in a class a member's attribute names the class's
  constant; an attribute class declared after the attribute is unknown (W1074), as is a name in an argument declared
  after it (E2003). Each diagnostic on dcc64's line. }

{$APPTYPE CONSOLE}

type
  TableAttribute = class(TCustomAttribute)
    constructor Create(const Name: string);
  end;

  [Table(1)]
  TFirst = class
    X: Missing1;
  end;

  TSecond = class
  const
    Inner = 'inner';
  var
    [Table(2)] F: Integer;
    G: Missing2;
    [Table(Inner)] H: Integer;
    [Table(3)] procedure M;
    [Table(4)] property P: Integer read F;
    [Table(Later)] function N: Integer;
  end;

  [Ahead]
  TThird = class
  end;

  AheadAttribute = class(TCustomAttribute)
  end;

  TRec = record
    [Table(5)] A: Integer;
    B: Missing3;
    case Integer of
      0: ([Table(6)] C: Integer);
      1: (D: Missing4);
  end;

  TColor = (Red, [Table(7)] Green, Blue);

  [Table(8)]
  TAlias = Missing5;

  [Ahead]
  TFourth = class
  end;

const
  [Table(9)] K = 1;
  L: Integer = 'a';

var
  [Table(10)] V: Integer;
  W: Missing6;

constructor TableAttribute.Create(const Name: string); begin end;

procedure TSecond.M;
begin
  Missing7;
end;

function TSecond.N: Integer;
begin
  Result := 0;
end;

[Table(11)]
procedure Q;
begin
  Missing8;
end;

procedure R([Table(12)] A: Integer);
begin
  Missing9;
end;

begin
  Missing10;
end.
