program StaticArrayPropertyAddressErrors;

{ @ of a static array property's element, as dcc64 37.0 checks it (TO-DO-PAS "Native Pascal: @ of an Element of a Static
  Array Property"): of a property a field reads taken, its element of one index or two, in brackets of their own or not,
  a record element and its field; of a property a method reads E2036, its element and itself; an element of a property a
  field reads assigned E2064. }

{$APPTYPE CONSOLE}

type
  TArr = array[0..3] of Integer;
  TArr2 = array[0..1, 0..1] of Integer;
  TRec = record
    X: Integer;
  end;
  TRecs = array[0..1] of TRec;
  TC = class
    FSA: TArr;
    FA2: TArr2;
    FRS: TRecs;
    FI: Integer;
    function GetSA: TArr;
    property MSA: TArr read GetSA;
    property SA: TArr read FSA;
    property A2: TArr2 read FA2;
    property RS: TRecs read FRS;
    property I: Integer read FI;
  end;

function TC.GetSA: TArr;
begin
  Result := FSA;
end;

var
  C: TC;
  P: Pointer;

begin
  C := TC.Create;
  P := @C.MSA[1];
  P := @C.MSA;
  P := @C.I;
  P := @C.SA[1];
  P := @C.A2[1, 1];
  P := @C.A2[1][0];
  P := @C.RS[1].X;
  P := @C.RS[1];
  P := @(C.SA[2]);
  C.SA[1] := 5;
end.
