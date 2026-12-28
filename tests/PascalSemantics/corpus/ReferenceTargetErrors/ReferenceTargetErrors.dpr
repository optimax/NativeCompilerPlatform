program ReferenceTargetErrors;

{ A reference to a routine, as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: A Pointer's Target of a Reference-to Type Not
  Called"): called where a name alone reads it, a variable's, a parameter's, a field's or a property's of Self or of a with
  statement's value, a class var's, a global variable's qualified by its unit's name; not its pointer's target, an element,
  a member named through a value or a type, nor a typecast to it, which are the reference itself, as a function's result:
  E2008 beside + and a comparison, E2015 beside another operator, E2010 given to a type, E2054 written, E2012 a condition,
  E2001 a case's selector, E2014 a statement (but a property's that its reader method reads); compared with nil, assigned,
  passed and called with its parentheses. }

{$APPTYPE CONSOLE}

type
  TRI = reference to function: Integer;
  PRI = ^TRI;
  TRP = reference to procedure;
  PRP = ^TRP;
  TRA = reference to function(A: Integer): Integer;
  PRA = ^TRA;
  TFI = function: Integer;
  PFI = ^TFI;
  TRec = record R: TRI; end;
  PRec = ^TRec;
  TC = class
    FR: TRI;
    class var CR: TRI;
    function GetR: TRI;
    property PR: TRI read FR;
    property GR: TRI read GetR;
    procedure M;
  end;

var
  RI, R2: TRI; P: PRI; RP: TRP; PP: PRP; RA: TRA; PA: PRA; FI: TFI; PF: PFI; Rec: TRec; PRc: PRec; O: TC;
  A: array[0..1] of TRI; DA: array of TRI; PPR: ^PRI; I: Integer; S: string; D: Double; B: Boolean;

function TC.GetR: TRI; begin Result := FR; end;

procedure TC.M;
begin
  I := FR + 1;
  I := CR + 1;
  I := PR + 1;
  I := Self.FR + 1;
end;

procedure Params(X: TRI; const Y: TRI; var Z: TRI);
begin
  I := X + Y + Z;
end;

procedure TakeI(X: Integer); begin end;
procedure TakeR(X: TRI); begin end;
function Seven: Integer; begin Result := 7; end;
function GetP: PRI; begin Result := nil; end;

begin
  P := @RI;
  // Called: a name alone, in parentheses too, a with statement's field, a global qualified by its unit's name.
  I := RI + 1;
  I := (RI) + 1;
  with Rec do I := R + 1;
  I := ReferenceTargetErrors.RI + 1;
  RI;
  // A pointer's target: the reference itself.
  I := P^ + 1;
  WriteLn(P^);
  I := P^;
  S := P^;
  D := P^;
  B := P^ = 3;
  P^;
  (P^);
  if P^ > 0 then ;
  I := (P^) + 1;
  I := P^ * 2;
  I := P^ - 1;
  I := P^ div 2;
  I := -P^;
  WriteLn(P^, 1);
  TakeI(P^);
  B := P^ = RI;
  B := P^ > RI;
  if P^ then ;
  case P^ of 1: ; end;
  I := Ord(P^);
  I := Length(P^);
  S := 'a' + P^;
  I := Integer(P^);
  I := PPR^^ + 1;
  PPR^^;
  I := GetP^ + 1;
  GetP^;
  // A procedure's and a function of parameters: E2008 and E2014, not called.
  PP := @RP;
  I := PP^ + 1;
  PP^;
  PA := @RA;
  I := PA^ + 1;
  PA^;
  // An element, a member through a value or a type, a typecast.
  I := A[0] + 1;
  I := DA[0] + 1;
  I := Rec.R + 1;
  I := PRc^.R + 1;
  I := PRc.R + 1;
  I := O.FR + 1;
  I := O.PR + 1;
  I := O.GR + 1;
  I := TC.CR + 1;
  I := TRI(P^) + 1;
  Rec.R;
  O.PR;
  O.GR;
  // Taken as the reference: no error.
  R2 := P^;
  TakeR(P^);
  B := P^ = nil;
  B := P^ <> nil;
  B := P^ = P^;
  B := Assigned(P^);
  I := P^();
  I := P^() + 1;
  WriteLn(P^());
  P^();
  PP^();
  I := PA^(2) + 1;
  R2 := Rec.R;
  // A plain function's target is called.
  FI := Seven;
  PF := @FI;
  I := PF^ + 1;
  WriteLn(PF^);
  I := PF^;
end.
