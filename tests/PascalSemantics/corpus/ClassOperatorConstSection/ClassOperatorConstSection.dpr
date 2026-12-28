program ClassOperatorConstSection;
{ A const among a class operator's parameters in a class, an old-style object type or a class helper, which dcc64 37.0
  reads as a section of constants (TO-DO-PAS "Native Pascal: A class operator's const Read as a const Section, as dcc64";
  what is left the Language Reference's section 16, item 283): E2123 at operator, operator a field's name, its parameter
  list an enumeration whose first name const is not ("Identifier expected"), the const beginning a section of constants
  in the type; in a class helper, whose end comes at the parenthesis, a section of the program's after "';' expected".
  The parameters are then read as constants, as dcc64 reads them: "'=' expected" after a name or a typed constant's
  type; a token that starts a value the value; a typed constant's semicolon ending it; other tokens skipped up to a
  value (E2003 for an undeclared name, E2026 for a class's name, E2010 'class of' for a typed constant of a class), or to
  end or a typed constant's semicolon, "Expression expected" there; then "';' expected" at another token than the
  semicolon, the tokens from it skipped up to an identifier, the next constant's name, or a semicolon. Each by dcc64's
  rule for errors close together (the one-line operator's errors within 10 columns of one before left out). The
  helper's constant TBase2 E2004 once its value is read. Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

type
  TAdd = class
    V: Integer;
    class operator Add
      (
      const
      L1
      ,
      R1
      :
      TAdd
      )
      :
      TAdd
      ;
  end;

  TEq = class
    V: Integer;
    class operator Equal(const Left2, Right2: TEq): TEq;
    procedure Show;
  end;

  TImp = class
    V: Integer;
    class operator Implicit
      (
      const
      Value3
      :
      Integer
      )
      :
      TImp
      ;
    procedure Show;
  end;

  TSub = class
    V: Integer;
    class operator Subtract
      (
      const
      L4
      :
      TSub
      ;
      const
      R4
      :
      TSub
      )
      :
      TSub
      ;
  end;

  TNeg = class
    V: Integer;
    class operator Negative
      (
      const
      Value5
      :
      Integer
      =
      5
      )
      :
      TNeg
      ;
  end;

  TObj = object
    V: Integer;
    class operator Multiply
      (
      const
      L6
      ,
      R6
      :
      TObj
      )
      ;
  end;

  TBase2 = class
    V: Integer;
  end;

  THelper = class helper for TBase2
    class operator Modulus
      (
      const
      L7
      ,
      R7
      :
      TBase2
      )
      :
      TBase2
      ;
    procedure Shown;
  end;

procedure TEq.Show;
begin
end;

procedure TImp.Show;
begin
end;

procedure THelper.Shown;
begin
end;

var
  J: Integer;
begin
  J := 'a';
end.
