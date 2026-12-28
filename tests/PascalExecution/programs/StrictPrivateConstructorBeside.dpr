program StrictPrivateConstructorBeside;

{$APPTYPE CONSOLE}

// A strict private constructor Create beside public class functions Create, of other parameters or in a descendant: each
// implementation is its declaration's, and a call reaches the constructor only where it is visible, as dcc64 37.0 takes
// them (TO-DO-PAS "Native Pascal: A Strict Private Constructor Beside a Class Function of One Name and Parameters"; one of
// the same parameters is E2252, and its implementations, the corpus's ImplementationsByVisibility).

(* Output:
TC class function x
TC constructor 1
TC made
TD class function 2
TE class function 3
TE constructor 4
TE made
TF class function 5
*)

type
  TC = class
  strict private
    constructor Create(A: Integer); overload;
  public
    class function Create(A: string): TC; overload;
    class function Make(A: Integer): TC;
  end;

  TD = class(TC)
  public
    class function Create(A: Integer): TD; overload;
  end;

  TE = class
  strict private
    constructor Create(A: Integer); overload;
  public
    class function Create(A: Int64): TE; overload;
    class function Make(A: Integer): TE;
  end;

  TF = class
  public
    class function Create(A: Integer): TF; overload;
  strict private
    constructor Create(A: string); overload;
  end;

constructor TC.Create(A: Integer);
begin
  Writeln('TC constructor ', A);
end;

class function TC.Create(A: string): TC;
begin
  Writeln('TC class function ', A);
  Result := nil;
end;

class function TC.Make(A: Integer): TC;
begin
  Result := Create(A);
end;

class function TD.Create(A: Integer): TD;
begin
  Writeln('TD class function ', A);
  Result := nil;
end;

constructor TE.Create(A: Integer);
begin
  Writeln('TE constructor ', A);
end;

class function TE.Create(A: Int64): TE;
begin
  Writeln('TE class function ', A);
  Result := nil;
end;

class function TE.Make(A: Integer): TE;
begin
  Result := Create(A);
end;

class function TF.Create(A: Integer): TF;
begin
  Writeln('TF class function ', A);
  Result := nil;
end;

constructor TF.Create(A: string);
begin
  Writeln('TF constructor ', A);
end;

var
  C: TC;
  E: TE;
  F: TF;
begin
  C := TC.Create('x');
  C := TC.Make(1);
  if C <> nil then Writeln('TC made');
  C.Free;
  TD.Create(2);
  E := TE.Create(3);
  E := TE.Make(4);
  if E <> nil then Writeln('TE made');
  E.Free;
  F := TF.Create(5);
  F.Free;
end.
