program ConstMissingEqualsWords;
{ A constant's declaration whose = is missing, read on as dcc64 37.0 reads it where the tokens after it reach a word
  (TO-DO-PAS "Native Pascal: A Constant's Missing = Read On Where dcc64 Reads It Otherwise"; what is left the Language
  Reference's section 16, item 283): var or const read as an inline declaration for the value, E2026 at the semicolon
  after it; type, threadvar, label, resourcestring and constructor "Expression expected" there, the value missing, the
  word starting its section or routine (a constructor outside a type E2003 at the token after its name). In a class's or
  a record's const section a name followed by another token than =, : or a comma is a constant whose = is missing too
  (a class operator's const among its parameters in a class), the untyped constant's semicolon skipped up to its value,
  a visibility's word then the value's name (E2003). An untyped constant's value after its = is missing is an expression,
  as after its = (A17 ( 1 , 2 ): "')' expected but ',' found"). Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

const
  A1
  )
  var
  V1
  :
  Integer
  ;
  A2
  var
  V2
  ,
  W2
  :
  Integer
  ;
  A3
  )
  const
  K3
  =
  1
  ;
  A4
  )
  const
  K4
  :
  Integer
  =
  1
  ;
  A5
  :
  Integer
  )
  var
  V5
  :
  array
  [
  0
  ..
  1
  ]
  of
  Integer
  ;
  A6
  )
  type
  T6
  =
  Integer
  ;

const
  A7
  )
  threadvar
  V7
  :
  Integer
  ;

const
  A8
  )
  label
  L8
  ;

const
  A9
  )
  resourcestring
  R9
  =
  'a'
  ;

const
  A17
  (
  1
  ,
  2
  )
  ;

const
  A18
  :
  Integer
  =
  (
  3
  )
  ;
  A19
  (
  4
  )
  ;
  A20
  -
  5
  ;

const
  A10
  )
  constructor
  Make10
  ;
begin
end;

type
  TCls = class
  const
    B1
    )
    var
    V11
    :
    Integer
    ;
  public
    W: Integer;
  end;

  TRec = record
  const
    B2
    )
    const
    K12
    =
    1
    ;
  var
    W: Integer;
  end;

  TPub = class
  const
    K13 = 1;
    B3
    ;
  public
    W13
    : Integer;
  end;

  TName = class
  const
    K14 = 1;
    B4
    Y14
    ;
  end;

  TEnd = class
  const
    K15 = 1;
    B5
    end;

  TOp = class
    V: Integer;
    class operator Add
      (
      const
      L16
      )
      var
      R16
      :
      TOp
      ;
      Y16
      =
      1
      ;
  end;

begin
end.
