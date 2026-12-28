program MemberlessOtherErrors;

{ A member named after a value, or a type, that has no members, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: E2671
  for a Member of an Untyped Pointer"): E2671 where no helper in scope extends the type, as here: an integer's, a
  character's, a Boolean's, a real's, a string's, a set's, an array's, an open array's, a procedural value's, a file's, a
  subrange's and an enumeration's value's (an element's name too), a literal's, an integer type's; an enumeration type's
  unknown member is E2003, a with statement's value E2018. }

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
  // Values without members.
  I := I.X;
  I := C.X;
  I := BO.X;
  I := D.X;
  S := S.ToUpper;
  I := S.X;
  I := ST.X;
  I := SA.X;
  I := DA.X;
  I := E.X;
  I := E.eA;
  I := Q.X;
  I := F.X;
  I := SB.X;
  I := (I + 1).X;
  I := 'abc'.X;
  I := 5.X;
  I := Integer.X;
  I := TSub.X;
  // An enumeration type's unknown member, a with statement's value.
  I := TE.X;
  with P do ;
  // A record's, through a pointer too: no error.
  I := PR.X;
  I := PPR^.X;
  I := O.X;
end.
