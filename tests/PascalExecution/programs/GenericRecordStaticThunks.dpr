program GenericRecordStaticThunks;
{ A generic record's static methods named other than in a call, which npas lowers once as templates of the record (TO-DO-PAS
  "Native Pascal: A Generic Record's Static Method Named Other Than in a Call, in Templates"; Documents/architecture/
  generics-v1-draft.md, sections 12.8 and 12.11, item 2's part 3): plain procedural values of its static methods, by their
  names alone and on the record's own type, a reference to a routine of one, given to a method of the record, the addresses of
  a static method by its name alone and on the record's own type, in the unit's templates and in the program at a closed
  instance, each value's @F against the method's address, a TMethod whose code is a static method's address called as a
  method pointer, a value of a type naming Int64 where the method names NativeInt, an exception through a procedural value,
  at an Integer, a Byte and a string, the unit built from its source and as a .nlib. The output is dcc64 37.0's, at -O0 and
  -O2 alike. Written for these checks. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils,
  GenericRecordStaticThunksUnit;

type
  TObjTwice = function(X: Integer): Integer of object;

var
  A: TNamed<Integer>;
  B: TNamed<Byte>;
  S: TNamed<string>;
  F, G: TTwice;
  N: TNameOf;
  R: TTwiceRef;
  U: TSum;
  P: Pointer;
  M: TMethod;

procedure RunFailing(F: TTwice);
begin
  try
    WriteLn(F(3));
  except
    on E: Exception do
      WriteLn(E.ClassName, ': ', E.Message);
  end;
end;

begin
  try
    F := A.Taken();
    G := TNamed<Integer>.Twice;
    WriteLn('a ', F(5), ' ', @F = @G, ' ', @F = A.Code, ' ', @F = Addr(TNamed<Integer>.Twice), ' ', A.Same(F), ' ', A.Same(G));
    P := @F;
    WriteLn('a code ', P = @TNamed<Integer>.Twice, ' ', A.Code = TNamed<Integer>.StaticCode, ' ', A.Code = A.BareCode, ' ', A.Code = B.Code);
    F := TNamed<Integer>.StaticTaken();
    WriteLn('a static ', F(6), ' ', @F = @G);
    N := A.NameTaken();
    WriteLn('a name ', N('n'), ' ', @N = @TNamed<Integer>.NameOf);
    R := A.RefTaken();
    WriteLn('a ref ', R(7));
    A.Tag := 100;
    WriteLn('a given ', A.Given(8));
    RunFailing(A.Failing());
    M.Code := A.Code;
    M.Data := Pointer(5);
    WriteLn('a method ', TObjTwice(M)(99));
    U := TNamed<Integer>.Sum;
    WriteLn('a sum ', U([1, 2, 3]), ' ', @U = @TNamed<Integer>.Sum, ' ', @U = A.SumCode);
    F := B.Taken();
    WriteLn('b ', F(5), ' ', @F = @TNamed<Byte>.Twice, ' ', @F = @TNamed<Integer>.Twice, ' ', B.Same(F), ' ', @F = B.Code);
    F := S.Taken();
    G := TNamed<string>.Twice;
    WriteLn('s ', F(5), ' ', @F = @G, ' ', S.Same(G), ' ', S.Code = @TNamed<string>.Twice);
    N := S.NameTaken();
    WriteLn('s name ', N('m'), ' ', @N = @TNamed<string>.NameOf);
    RunFailing(S.Failing());
  except
    on E: Exception do
      WriteLn(E.ClassName, ': ', E.Message);
  end;
end.

(* Output:
a 14 TRUE TRUE TRUE TRUE TRUE
a code TRUE TRUE TRUE FALSE
a static 16 TRUE
a name n4 TRUE
a ref 18
a given 120
Exception: fails3
a method 14
a sum 10 TRUE TRUE
b 11 TRUE FALSE TRUE TRUE
s 18 TRUE TRUE TRUE
s name m8 TRUE
Exception: fails3
*)

(* Libraries: GenericRecordStaticThunksUnit *)
