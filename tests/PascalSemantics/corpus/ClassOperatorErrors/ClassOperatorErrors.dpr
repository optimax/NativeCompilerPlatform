program ClassOperatorErrors;
{ A class operator in a class or a class helper, which dcc64 37.0 does not read there (TO-DO-PAS "Native Pascal: E2123
  for a Class's class operator, as dcc64"; the Language Reference's section 16, item 283): E2123 at operator, class
  taken away, operator then a field's name read on as dcc64 reads names without their colon (the operator's name another
  name, its parameter list an enumeration, whose members are declared and the class's name among them E2004, taking the
  name; a method after the names their procedural type, its name E2070; in a helper each name a field, E2599, each other
  token "'END' expected"), by dcc64's rule for errors close together; no operator declared, so that its implementation
  is E2037 where the class's name now names an enumeration's member, its Result a value of no type, and E2003 at the
  token after its name where the type has nothing of that name. A record helper's class operator is taken. Written for
  these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

type
  TAdd = class
    V: Integer;
    class operator Add
      (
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
    class operator Equal(Left2, Right2: TEq): Boolean;
    procedure Show;
  end;

  TNeg = class
    class operator Negative;
  end;

  TBase = class
    V: Integer;
  end;

  TBaseHelper = class helper for TBase
    class operator Subtract
      (
      L3
      ,
      R3
      :
      TBase
      )
      :
      TBase
      ;
    procedure Show;
  end;

  TOtherHelper = class helper for TObject
    class operator Multiply(Left4, Right4: TObject): TObject;
  end;

  TRec = record
    V: Integer;
  end;

  TRecHelper = record helper for TRec
    class operator Add(const A, B: TRec): TRec;
  end;

class operator TAdd.Add(L1, R1: TAdd): TAdd;
begin
  Result := L1;
end;

class operator TBaseHelper.Subtract
  (L3, R3: TBase): TBase;
begin
end;

procedure TBaseHelper.Show;
begin
end;

class operator TBase.Divide
  (Left5, Right5: TBase): TBase;
begin
end;

class operator TRecHelper.Add(const A, B: TRec): TRec;
begin
  Result.V := A.V + B.V;
end;

var
  J: Integer;
begin
  J := 'a';
end.
