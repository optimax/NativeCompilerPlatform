program GenericRecordMethodThunks;
{ A generic record's methods named other than in a call, which npas lowers once as templates of the record (TO-DO-PAS "Native
  Pascal: Generic Records' Remaining Forms as Templates"; Documents/architecture/generics-v1-draft.md, sections 12.8 and 12.11,
  item 2's part 3): method pointers of Self's methods, of a var and a const parameter's of the record's own type, a method
  pointer given to a method of the record, the address of a method on the record's own type, in the unit's templates and in
  the program at a closed instance, their TMethod's code against the method's address, a TMethod made back into a method
  pointer, an exception through a method pointer and through one made of a TMethod, at an Integer, a Byte and a string, the
  unit built from its source and as a .nlib. The output is dcc64 37.0's, at -O0 and -O2 alike. Written for these checks. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils,
  GenericRecordMethodThunksUnit;

var
  A, A2: TNamed<Integer>;
  B: TNamed<Byte>;
  S: TNamed<string>;
  G, H: TGet;
  P: TStep;
  J: TJoin;
  M: TMethod;

procedure RunFailing(const G: TGet);
begin
  try
    WriteLn(G());
  except
    on E: Exception do
      WriteLn(E.ClassName, ': ', E.Message);
  end;
end;

begin
  try
    A.Tag := 1;
    G := A.Taken();
    A.Tag := 2;
    WriteLn('a ', G(), ' ', TMethod(G).Data = @A, ' ', TMethod(G).Code = @TNamed<Integer>.Show, ' ', A.Same(G));
    WriteLn('a code ', A.Code = @TNamed<Integer>.Show, ' ', TCalls.CodeOf<Integer> = @TNamed<Integer>.Show, ' ', A.Code = B.Code);
    H := A.Show;
    WriteLn('a closed ', H(), ' ', TMethod(H).Code = TMethod(G).Code, ' ', A.Same(H), ' ', A.Given);
    M := TMethod(G);
    A.Tag := 3;
    H := TGet(M);
    WriteLn('a back ', H());
    G := A.OtherOf(A2);
    A2.Tag := 4;
    WriteLn('a other ', G(), ' ', TMethod(G).Data = @A2, ' ', A2.Same(G), ' ', A.Same(G));
    G := A.ConstOf(A2);
    A2.Tag := 5;
    WriteLn('a const ', G(), ' ', TMethod(G).Data = @A2);
    G := TCalls.OfRecord<Integer>(A);
    WriteLn('a of ', G(), ' ', A.Same(G));
    P := A.Stepper();
    P;
    P;
    WriteLn('a stepped ', A.Tag, ' ', TMethod(P).Code = @TNamed<Integer>.Bump);
    J := A.Joiner();
    WriteLn('a joined ', J(10, 'j'), ' ', TMethod(J).Code = @TNamed<Integer>.Joined);
    RunFailing(A.Failing());
    M := TMethod(A.Failing());
    RunFailing(TGet(M));
    B.Tag := 7;
    G := B.Taken();
    WriteLn('b ', G(), ' ', TMethod(G).Code = @TNamed<Byte>.Show, ' ', TMethod(G).Code = @TNamed<Integer>.Show, ' ', B.Same(G));
    G := TCalls.OfRecord<Byte>(B);
    WriteLn('b of ', G(), ' ', B.Code = @TNamed<Byte>.Show, ' ', B.Given);
    S.Tag := 9;
    S.V := 'x';
    G := S.Taken();
    WriteLn('s ', G(), ' ', TMethod(G).Code = @TNamed<string>.Show, ' ', S.Same(G));
    H := S.Show;
    WriteLn('s closed ', H(), ' ', TMethod(G).Code = TMethod(H).Code, ' ', S.Given);
    J := S.Joiner();
    WriteLn('s joined ', J(1, 'k'));
    RunFailing(S.Failing());
  except
    on E: Exception do
      WriteLn(E.ClassName, ': ', E.Message);
  end;
end.

(* Output:
a show4:2 TRUE TRUE TRUE
a code TRUE TRUE FALSE
a closed show4:2 TRUE TRUE show4:2
a back show4:3
a other show4:4 TRUE TRUE FALSE
a const show4:5 TRUE
a of show4:3 TRUE
a stepped 5 TRUE
a joined j15 TRUE
Exception: fails5
Exception: fails5
b show1:7 TRUE FALSE TRUE
b of show1:7 TRUE show1:7
s show8:9 TRUE TRUE
s closed show8:9 TRUE show8:9
s joined k10
Exception: fails9
*)

(* Libraries: GenericRecordMethodThunksUnit *)
