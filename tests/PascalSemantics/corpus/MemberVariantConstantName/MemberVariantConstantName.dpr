program MemberVariantConstantName;
{ A typed constant of a variant or a file in a type's const section given a value that starts with a name, as dcc64 37.0
  reads it in its probes: E2071 at the name, which starts the section's next declaration, as in a program's const
  section: K; then end, "Expression expected" (its "'=' expected" at the semicolon left out within 10 columns of the
  E2071); K; then W = 5, W undeclared, the value of K; K; then var F: Integer, the inline declaration's E2026; K = 4
  declaring TC4.K; K; then public, the value's name, then "';' expected" at procedure; Lost the next constant's name;
  in a record, a class helper, a record helper, an old-style object type and a nested class alike, of Text and
  OleVariant too. Written for these checks (TO-DO-PAS "Native Pascal: A Class's Variant Constant Whose Value Starts With
  a Name, as dcc64", its probes); the lines are dcc64 37.0's. }
{$APPTYPE CONSOLE}

const
  K = 3;

type
  TC1 = class
  const
    V: Variant = K;
  end;

  TC2 = class
  const
    V: Variant = K;
    W = 5;
  end;

  TC3 = class
  const
    V: Variant = K;
  var
    F: Integer;
  end;

  TR3 = record
  const
    V: Variant = K;
  var
    G: Integer;
  end;

  TC4 = class
  const
    V: Variant = K = 4;
  end;

  TC5 = class
  const
    F: Text = K;
  end;

  TC6 = class
  const
    V: Variant = K;
  public
    procedure M;
  end;

  TC7 = class
  const
    V: Variant = Lost;
  end;

  TH1 = class helper for TObject
  const
    V: Variant = K;
    W1 = 5;
  end;

  TH2 = record helper for Integer
  const
    V: Variant = K;
  end;

  TOb = object
  const
    V: Variant = K;
  end;

  TC9 = class
  type
    TN = class
    const
      V: Variant = K = 4;
    end;
  end;

  TC10 = class
  const
    V: OleVariant = K;
    W2 = 5;
  end;

procedure TC6.M;
begin
end;

begin
  WriteLn(TC4.K, TC9.TN.K);
end.
