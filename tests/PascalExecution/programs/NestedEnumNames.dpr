program NestedEnumNames;

{$APPTYPE CONSOLE}

{ An enumeration declared in a type's declaration has its names seen in the unit and in the units that use it, as dcc64
  37.0 sees them (TO-DO-PAS "Native Pascal: A Nested Enumeration's Names Seen in Its Unit"): a class's, a record's, a
  nested class's, a generic class's and an anonymous field type's, in the unit's routines and methods and in this
  program, a later unit's names of their names first (kD, rGreen); a program's own class's too. A scoped enumeration's
  names are not, nor the types' names. The output is dcc64's. }

uses NestedEnumUnit, NestedEnumOther;

type
  TLocal = class
  type
    TLocalKind = (qA, qB, qC);
  end;

var
  B: TBase;
  R: TRec;
  K: TBase.TKind;
  D: TOuter.TInner.TDeep;
  X: TBox;
  P: TPair;
begin
  Writeln(Ord(kC));
  Writeln(Ord(kA), ' ', Ord(kB));
  Writeln(InUnit, ' ', Hidden);
  Writeln(kD);
  Writeln(Ord(rGreen), ' ', Ord(rBlue));
  B := TBase.Create;
  B.K := kB;
  Writeln(Ord(B.K), ' ', B.Twice);
  B.Free;
  R.C := rBlue;
  Writeln(Ord(R.C));
  K := kC;
  Writeln(KindName(K), ' ', KindName(kA));
  Writeln(Ord(TScoped.TMode.mTwo));
  D := dZ;
  Writeln(Ord(D), ' ', Ord(dY));
  Writeln(Ord(High(TBase.TKind)), ' ', Ord(Succ(kA)), ' ', SizeOf(kC));
  X := TBox.Create;
  X.State := sDone;
  Writeln(Ord(X.State), ' ', Ord(sBusy));
  X.Free;
  P.Side := pRight;
  Writeln(Ord(P.Side), ' ', Ord(gC), ' ', Ord(qB));
end.

(* Output:
2
0 1
22 2
77
0 2
1 6
2
kC kA
1
2 1
3 1 1
2 1
1 2 1
*)
