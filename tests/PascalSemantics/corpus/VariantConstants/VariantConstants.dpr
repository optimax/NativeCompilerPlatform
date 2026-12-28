program VariantConstants;
{ Typed constants and initialized variables of variants, as dcc64 37.0 reports them (TO-DO-PAS "Native Pascal: E2071 for
  a Typed Constant of a Variant, as dcc64"): a value given to a Variant or an OleVariant, to a record constant's variant
  field and to an array constant's element of a variant, E2071 at it, the rest of its constant unread; a record constant
  that gives no value to its record's variant fields taken. A bracketed list, or a + join of such lists, given to a dynamic
  array of variants, its elements read, then E2026 at the token after it where a variant is given an element that is no
  list; [] and [[]] taken, a list given to a variant E2010, a list with a range E2010, a join with - E2015. }
{$APPTYPE CONSOLE}
type
  TVarArr = array of Variant;
  TRec = record
    A: Integer;
    V: Variant;
  end;
  TOuter = record
    B: Integer;
    R: TRec;
  end;
  TStat = array[0..1] of Variant;
  TRecs = array[0..1] of TRec;

const
  K = 3;

  C1: Variant = 5;

  C2: OleVariant = 'x';

  C3: Variant = nil;

  C4: Variant = ();

  C5: TRec = (A: 1; V: 2);

  C6: TRec =
    (
    A: 'x';
    V: 2
    );

  C7: TRec = (A: 1);

  C8: TOuter = (B: 1; R: (A: 2));

  C9: TStat = (1, 2);

  C10: TStat =
    (
    1,
    2
    );

  C11: TStat = ();

  C12: TRecs = ((A: 1), (A: 2));

  C13: TRec = (A: 1; V: 'a' + 1);

  C14: TRec = ();

  L1: TArray<Variant> = [1, 2];

  L2: TVarArr = [1];

  L3: TArray<OleVariant> = [1];

  L4: TArray<TArray<Variant>> = [[1]];

  L5: array[0..0] of TArray<Variant> = ([1]);

  L6: TArray<Variant> = [1] + [2];

  L7: TArray<Variant> = [
    1,
    Nope,
    2
    ];

  L8: TArray<Variant> = [
    1 + 'a',
    2
    ];

  L9: TArray<Variant> = [
    K,
    2
    ];

  L10: TArray<TArray<Variant>> = [
    [],
    [1],
    [Nope2]
    ];

  L11: TArray<Variant> = [];

  L12: TArray<TArray<Variant>> = [[]];

  L13: TArray<TArray<Variant>> = [[], []];

  L14: TArray<TArray<Variant>> = [[]] + [[]];

  L15: TArray<TArray<Variant>> = [[1] + [2]];

  L16: TArray<TArray<TArray<Variant>>> = [[[1]]];

  L17: TArray<Variant> = nil;

  L18: TArray<TArray<Integer>> = [[1]];

  E1: TArray<Variant> = [[]];

  E2: TArray<TArray<Variant>> = [1];

  E3: TArray<Variant> = [1..2];

  E4: TArray<Variant> = [1] - [2];

  E5: TArray<Variant> = 5;

  E6: TArray<TArray<Variant>> = [[1..2]];

var
  G1: Variant = 5;

  G2: TArray<Variant> = [AnsiString('x')];

  G3: TArray<Integer> = [1, 2];

  G4: TStat = (1, 2);

  G5: TArray<Variant> = [1,
    2];

procedure P;
const
  P1: Variant = 'a';
begin
  WriteLn(P1);
end;

begin
  WriteLn(C1, G1);
end.
