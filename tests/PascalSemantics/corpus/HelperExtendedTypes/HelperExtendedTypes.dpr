program HelperExtendedTypes;
{ A record helper and a class helper for a type they cannot extend (TO-DO-PAS "Native Pascal: Record and Class Helpers
  for Types They Cannot Extend"), on dcc64 37.0's lines and with its codes: a record helper for a class (TObject among
  them), a class reference (TClass among them), an interface, a procedural type (a method pointer and a method reference
  too) or a static array is E2474, a class helper for anything but a class (a class reference, an interface, a
  procedural type, a pointer, an ordinal, a real, a string, an array, a record, a set, a file, a variant) E2021, each at
  the token after the extended type: its first member's, or the helper's end. A record helper for a pointer, an ordinal,
  a string, a dynamic array, a record, a set, a file or a variant is taken, as is a class helper for a class. Written for
  these checks. }

{$APPTYPE CONSOLE}

type
  TC = class
  end;
  TCRef = class of TC;
  TR = record
    X: Integer;
  end;
  TProc = procedure;
  TMeth = procedure of object;
  TRef = reference to procedure;
  PInt = ^Integer;
  TE = (eA, eB);
  TS = set of TE;
  TA = array[0..1] of Integer;
  TA2 = array[0..1, 0..1] of Byte;
  TDA = array of Integer;
  TF = file of Integer;
  IFoo = interface
  end;
  TCAlias = TC;

  RH1 = record helper for TObject
    procedure M;
  end;
  RH2 = record helper for TC end;
  RH3 = record helper for TCRef end;
  RH4 = record helper for TClass end;
  RH5 = record helper for IInterface end;
  RH6 = record helper for IFoo
    function F: Integer;
  end;
  RH7 = record helper for TProc end;
  RH8 = record helper for TMeth end;
  RH9 = record helper for TRef end;
  RH10 = record helper for TA end;
  RH11 = record helper for TA2
  end;
  RH12 = record helper for TCAlias end;
  RH13 = record helper for
    TC end;

  RO1 = record helper for PInt end;
  RO2 = record helper for Pointer end;
  RO3 = record helper for Integer end;
  RO4 = record helper for Char end;
  RO5 = record helper for Double end;
  RO6 = record helper for string end;
  RO7 = record helper for ShortString end;
  RO8 = record helper for TE end;
  RO9 = record helper for TS end;
  RO10 = record helper for TDA end;
  RO11 = record helper for TR end;
  RO12 = record helper for TF end;
  RO13 = record helper for Variant end;
  RO14 = record helper for TGUID end;

  CH1 = class helper for TCRef end;
  CH2 = class helper for TClass end;
  CH3 = class helper for IInterface end;
  CH4 = class helper for TProc end;
  CH5 = class helper for TRef end;
  CH6 = class helper for PInt end;
  CH7 = class helper for Pointer end;
  CH8 = class helper for Integer
    procedure M;
  end;
  CH9 = class helper for Boolean end;
  CH10 = class helper for Double end;
  CH11 = class helper for string end;
  CH12 = class helper for TE end;
  CH13 = class helper for TS end;
  CH14 = class helper for TA end;
  CH15 = class helper for TDA end;
  CH16 = class helper for TR end;
  CH17 = class helper for TF end;
  CH18 = class helper for Variant end;
  CH19 = class helper for TGUID end;

  CO1 = class helper for TObject end;
  CO2 = class helper for TC end;
  CO3 = class helper for TCAlias end;

procedure RH1.M; begin end;
function RH6.F: Integer; begin Result := 0; end;
procedure CH8.M; begin end;

begin
end.
