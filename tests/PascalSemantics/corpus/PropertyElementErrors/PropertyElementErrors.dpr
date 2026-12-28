program PropertyElementErrors;

{$APPTYPE CONSOLE}

{ An element of a property's value written, as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: An Element Assigned Through a
  Dynamic Array Property", "Native Pascal: An Element of a TList<TArray<Integer>> Indexed Twice"), each error on dcc64's line:
  an element of an array property's value of a static array type, a character of a list's string, a field of a record
  property's value and of a list's record E2064, a static array property's element given to a var parameter E2197; a
  dynamic array property's element given to a var parameter or its address taken, an array property's value's element
  written, given to a var parameter or its address taken, and an array property given its indexes, no error. }

uses
  System.Generics.Collections;

type
  TSA = array[0..2] of Integer;
  TPoint2 = record
    X, Y: Integer;
  end;
  TC = class
    FA: TArray<Integer>;
    FSA: TSA;
    FP: TPoint2;
    function GetRow(I: Integer): TSA;
    function GetItem(I: Integer): TArray<Integer>;
    procedure SetItem(I: Integer; const V: TArray<Integer>);
    property Rows[I: Integer]: TSA read GetRow;
    property Items[I: Integer]: TArray<Integer> read GetItem write SetItem;
    property SA: TSA read FSA write FSA;
    property A: TArray<Integer> read FA write FA;
    property P: TPoint2 read FP write FP;
  end;

function TC.GetRow(I: Integer): TSA; begin Result := FSA; end;
function TC.GetItem(I: Integer): TArray<Integer>; begin Result := FA; end;
procedure TC.SetItem(I: Integer; const V: TArray<Integer>); begin FA := V; end;
procedure TakeVar(var X: Integer); begin end;

var
  C: TC;
  LS: TList<string>;
  LP: TList<TPoint2>;
  Q: Pointer;

begin
  C := TC.Create;
  C.Rows[0][1] := 5;
  LS[0][1] := 'x';
  TakeVar(C.A[1]);
  TakeVar(C.SA[1]);
  TakeVar(C.Items[0][1]);
  Q := @C.A[1];
  Q := @C.Items[0][0];
  C.Items[0][1] := 3;
  C.P.X := 1;
  LP[0].X := 2;
  C.Items[0] := nil;
end.
