program ManagementOperatorsTwice;
{ A record's second class operator Initialize or Finalize (TO-DO-PAS "Native Pascal: Initialize and Finalize Operators
  Without Parameters, as dcc64"), with or without a parameter: E2646 or E2647 at its heading's semicolon, after its
  parameter's error, which leaves it out by dcc64's rule for errors close together; neither is overload, so that the
  second is E2254 at its name where its key is another's (the operator named '&op_Finalize'), E2252 at the token after
  it where it is the first's, then E2065 where nothing implements it. One without a parameter is taken, a method of the
  record, its fields named bare. Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

type
  TFin = record
    V: Integer;
    class operator Finalize;
    class
      operator
      Finalize
      (
      var
      Dest
      :
      TFin
      )
      ;
  end;

  TSame = record
    V: Integer;
    class operator Initialize;
    class operator Initialize;
  end;

  TWrong = record
    V: Integer;
    class operator Initialize;
    class operator Initialize(out Dest: Integer);
  end;

  TOut = record
    V: Integer;
    class operator Initialize(out Dest: TOut);
    class operator Initialize(out Dest: TOut);
  end;

  TFields = record
    V: Integer;
    class operator Initialize;
    class operator Finalize;
  end;

class operator TFin.Finalize(var Dest: TFin);
begin
end;

class operator TFin.Finalize;
begin
  V := 0;
end;

class operator TSame.Initialize;
begin
end;

class operator TWrong.Initialize;
begin
end;

class operator TWrong.Initialize(out Dest: Integer);
begin
end;

class operator TOut.Initialize(out Dest: TOut);
begin
end;

class operator TFields.Initialize;
begin
  V := 1;
end;

class operator TFields.Finalize;
begin
  Self.V := 0;
end;

var
  J: Integer;
begin
  J := 'a';
end.
