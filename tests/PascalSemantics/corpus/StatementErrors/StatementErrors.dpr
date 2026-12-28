program StatementErrors;
{ Wrong statements (TO-DO-PAS "Native Pascal: Expressions, Overloads and Conversions"): an assignment of another type
  (E2010) or to no variable (E2064) or to a property without a writer (E2129), a property without a reader read
  (E2130), a condition that is no Boolean (E2012), a for loop over a real (E2032), a case over a real (E2001) and a
  label of another type (E2010), an expression as a statement (E2014), Break outside a loop (E2097), Exit with a value
  of another type (E2010), an index on a value that is no array (E2016) or on an object without a default property
  (E2149), ^ on no pointer (E2017), @ of a constant (E2036), a goto out of a try statement and one from a finally
  clause into its try statement's body (E2127). Written for these checks. }

type
  TCounter = class
  private
    FCount: Integer;
    procedure SetLimit(Value: Integer);
  public
    property Count: Integer read FCount;
    property Limit: Integer write SetLimit;
  end;

const
  Ten = 10;

procedure TCounter.SetLimit(Value: Integer);
begin
end;

function Name: string;
begin
  Exit(5);
end;

procedure Jumps;
label
  Inside, Outside;
begin
  try
  Inside:
    goto Outside;
  finally
    goto Inside;
  end;
Outside:
end;

var
  I: Integer;
  D: Double;
  S: string;
  P: Pointer;
  Counter: TCounter;

begin
  I := 'text';
  Ten := 5;
  Counter.Count := 1;
  I := Counter.Limit;
  if I then
    I := 0;
  for D := 1 to 5 do
    ;
  case D of
    1: ;
  end;
  case I of
    'a': ;
  end;
  I + 1;
  Break;
  I := I[0];
  S := Counter[0];
  I := I^;
  P := @Ten;
  try
    I := 1;
  except
    on E: TObject when I do
      ;
  end;
end.
