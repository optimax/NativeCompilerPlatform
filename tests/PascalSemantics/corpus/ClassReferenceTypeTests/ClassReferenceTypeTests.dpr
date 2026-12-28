program ClassReferenceTypeTests;

{$APPTYPE CONSOLE}

{ is and as with a class reference type's name, and with a distinct class type, as dcc64 37.0 takes them (TO-DO-PAS
  "Native Pascal: is and as With a Class Reference Type's Name, as dcc64", its probes), each on dcc64's line: a class
  reference type's name is its class's, an alias's and another unit's too, as's value of the class (A as TBK a TB), E2010
  naming the classes where they are unrelated (A is TUK: 'TA' and 'TU'), in the main block, a routine, a method and a
  generic body; a class reference's value E2015 before it, nil E2015. A distinct class type (TDistinct = type TA) is a class
  beside TA with TA's parent: Di is TA, A is TDistinct, A is TDK, B is TDistinct and DD is TA (TDD = class(TDistinct)) are
  E2010; Di is TX, X is TDistinct, Di is TDD, DD is TDistinct, Di is TObject and O is TDistinct are taken. }

uses
  ClassReferenceTypeUnit;

type
  TX = class end;
  TA = class(TX) end;
  TB = class(TA) end;
  TU = class end;
  TAK = class of TA;
  TBK = class of TB;
  TUK = class of TU;
  TFK = class of TObject;
  TAKK = TAK;
  TDistinct = type TA;
  TDK = class of TDistinct;
  TDD = class(TDistinct) end;

  TTester = class
    F: TA;
    procedure Test;
  end;

  TGen<T: TA> = class
    procedure Test(V: T);
  end;

var
  X: TX;
  A: TA;
  B: TB;
  U: TU;
  O: TObject;
  K: TAK;
  Di: TDistinct;
  DD: TDD;
  Bo: Boolean;
  Other: TOtherBase;

procedure TTester.Test;
begin
  Bo := F is TBK;
  Bo := F is TUK;
  F := F as TBK;
  U := F as TUK;
end;

procedure TGen<T>.Test(V: T);
begin
  Bo := V is TBK;
  Bo := V is TUK;
end;

procedure InRoutine(P: TA);
var
  L: TB;
begin
  L := P as TBK;
  Bo := P is TAKK;
  Bo := P is TUK;
  Bo := P is TOtherKind;
end;

begin
  Bo := A is TAK;
  Bo := A is TBK;
  Bo := O is TAK;
  Bo := U is TAK;
  Bo := A is TUK;
  Bo := A is TAKK;
  Bo := B is TFK;
  Bo := K is TAK;
  Bo := nil is TAK;
  B := A as TBK;
  O := O as TFK;
  A := O as TAK;
  A := A as TUK;
  A := nil as TAK;
  if (A is TUK) or not (U is TBK) then;
  Bo := Other is TOtherKind;
  Bo := A is TOtherKind;
  Bo := A is ClassReferenceTypeUnit.TOtherKind;
  Other := A as TOtherKind;
  Bo := Di is TA;
  Bo := A is TDistinct;
  Bo := A is TDK;
  Bo := B is TDistinct;
  Bo := DD is TA;
  A := Di as TA;
  A := A as TDistinct;
  Bo := Di is TX;
  Bo := X is TDistinct;
  Bo := Di is TDD;
  Bo := DD is TDistinct;
  Bo := Di is TObject;
  Bo := O is TDistinct;
  Bo := Di is TDK;
  Di := Di as TDistinct;
end.
