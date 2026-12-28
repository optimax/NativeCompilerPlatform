program InlineDeclarationOperands;

{$APPTYPE CONSOLE}

{ An inline var or const where an operand should be, which dcc64 37.0 reads as among statements (TO-DO-PAS "Native
  Pascal: What dcc64 Still Reads Otherwise After a Broken Property Index List", its probes), each on dcc64's line: a
  declaration of no value, as a procedure's call (E2010 'procedure, untyped pointer or untyped parameter', E2008 beside an
  operator, E2012 for a condition, E2054 written; a conditional expression's false value E2010 beside the true one's
  type), the name declared after it (K := 'a' E2010, a constant's E2064); in a constant's value (E2008) and a parameter's
  default (E2026) too. An inline variable's, an inline constant's or a for var loop's name of the routine's local,
  parameter or Result is E2004, in a block inside too, the name declared all the same, its block's uses its own. }

const
  A = 1 + var B: Integer := 1;
  C = 2;

var
  X: Integer;

procedure Defaulted(N: Integer = var K: Integer := 1);
begin
  X := 'a';
end;

procedure Assigned1;
begin
  X := var K: Integer := 1;
  K := 'b';
end;

procedure Added;
begin
  X := 1 + var K: Integer;
  X := 'c';
end;

procedure Condition;
begin
  if var K: Boolean then X := 1;
  X := 'd';
end;

procedure Written;
begin
  WriteLn(var K: Integer := 1);
  X := 'e';
end;

procedure Inferred;
begin
  X := var K := 1 + 2 * X;
  X := 'f';
end;

procedure Constant;
begin
  X := const K: Integer = 1;
  K := 2;
end;

procedure Parenthesized;
begin
  X := (var K: Integer);
  X := 'g';
end;

procedure FalseValue;
begin
  X := if X = 0 then 1 else var K: Integer := 2;
  X := 'h';
end;

procedure LocalNamed;
var
  L: Integer;
begin
  X := var L: Integer := 1;
end;

procedure LocalShadowed;
var
  L: Integer;
begin
  var L: string := 'a';
  L := 1;
end;

procedure ParameterInBlock(N: Integer);
begin
  if N = 0 then
  begin
    var N: string := 'a';
    N := 2;
  end;
  N := 'i';
end;

function ResultNamed: Integer;
begin
  var Result: Integer := 1;
end;

procedure ConstantNamed;
const
  C = 1;
var
  L: Integer;
begin
  var C: Integer := 1;
  const L = 2;
end;

procedure LoopNamed;
var
  L: Integer;
begin
  for var L := 1 to 2 do ;
  for var X := 1 to 2 do ;
end;

begin
end.
