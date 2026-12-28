program MemberlessValueErrors;

{ A member named after a pointer, which has none, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: E2671 for a Member
  of an Untyped Pointer"): E2671 where no helper in scope extends the type, as here. An untyped Pointer's (a variable's,
  a function's result, a property's, a field's, an element's, its target's, an object constructor's call's, nil's, a
  typecast's, Pointer's type), a typed pointer's to what is no record nor class, an open array's; a record's through a
  pointer is the record's member. }

{$APPTYPE CONSOLE}

type
  TObj = object
    X: Integer;
    constructor Init;
    function Make: Pointer;
  end;
  PObj = ^TObj;
  TB = class
    function F: Pointer;
    property PP: Pointer read F;
  end;
  TRec = record X: Integer; P: Pointer; end;
  PRec = ^TRec;
  PPRec = ^PRec;
  TE = (eA, eB);
  TS = set of TE;
  TSub = 1..5;
  TProc0 = procedure;

constructor TObj.Init; begin end;
function TObj.Make: Pointer; begin Result := nil; end;
function TB.F: Pointer; begin Result := nil; end;
function GetP: Pointer; begin Result := nil; end;

var
  P: Pointer; B: TB; O: TObj; I: Integer; R: TRec; PO: PObj; A: array[0..1] of Pointer;
  PI: PInteger; PC: PChar; PPR: PPRec; PR: PRec; Q: TProc0; PP: PPointer; E: TE; F: Text;
  C: Char; BO: Boolean; D: Double; S: string; ST: TS; SA: array[0..1] of Integer; DA: array of Integer; SB: TSub;

procedure Open(const OA: array of Integer);
var
  J: Integer;
begin
  J := OA.X;
end;

begin
  // An untyped Pointer.
  P.X := 1;
  I := P.X;
  B.F.X := 1;
  I := B.F.X;
  O.Init.X := 1;
  I := O.Init().X;
  I := GetP.X;
  I := GetP().X;
  I := B.PP.X;
  I := R.P.X;
  I := A[0].X;
  I := P^.X;
  I := (P^).X;
  I := O.Make.X;
  P.M;
  P.X;
  I := nil.X;
  I := Pointer(PO).X;
  I := (P).X;
  I := P.X.Y;
  P.X(1);
  I := P.Create;
  I := Pointer.X;
  // A typed pointer to what is no record nor class.
  I := PI.X;
  I := PC.X;
  I := PPR.X;
  I := PP.X;
  I := PP^.X;
  // A record's, through a pointer too: no error.
  I := PR.X;
  I := PPR^.X;
  I := O.X;
end.
