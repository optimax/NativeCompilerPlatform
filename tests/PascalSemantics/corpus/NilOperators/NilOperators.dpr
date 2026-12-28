program NilOperators;

{ A comparison or arithmetic with a nil operand beside a type that takes no nil (TO-DO-PAS "Native Pascal: Operators With
  nil as dcc64 Reports Them"), as dcc64 37.0 reports it: E2015 for arithmetic and for an integer or a record compared,
  E2008 for a real, a character, a Boolean, an enumeration or a Variant compared, E2010 naming nil's type Pointer for a
  string compared, then W1058 (TO-DO-PAS "Native Pascal: E2010 for a String Beside a Record's Operator"), W1058 before a
  character's E2008 and a left Variant's (TO-DO-PAS "Native Pascal: W1058 Before E2008 of a Char Compared With a Number" and "Native Pascal: W1058 Before E2008 of a Variant Compared With nil"). }

{$APPTYPE CONSOLE}

type
  TRec = record
    X: Integer;
  end;
  TColor = (Red, Green);
  TSmall = 1..9;

var
  S: string;
  I: Integer;
  D: Double;
  R: TRec;
  C: Char;
  B: Boolean;
  E: TColor;
  P: Pointer;
  V: Variant;
  T: TSmall;
  O: TObject;
  A: array of Integer;

begin
  if I = nil then;
  if S = nil then;
  if D = nil then;
  if C <> nil then;
  if B = nil then;
  if E = nil then;
  if nil = I then;
  I := I + nil;
  D := D * nil;
  if R = nil then;
  if P = nil then;
  if I < nil then;
  if V = nil then;
  if T = nil then;
  if O = nil then;
  if A = nil then;
  V := V + nil;
  if nil <> E then;
  I := nil - I;
end.
