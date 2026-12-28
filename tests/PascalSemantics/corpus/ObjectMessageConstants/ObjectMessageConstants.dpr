program ObjectMessageConstants;
{ An old-style object type's message method and its second constant (TO-DO-PAS "Native Pascal: An Object Message
  Method's Second Constant"), on dcc64 37.0's lines and with its codes. Where dcc64 takes message (first, or after
  reintroduce and overload only) it reads a second constant after it, an integer constant of 32 bits at most as virtual's
  index (E2010 naming another type, E2026 for no constant, E2003), "Expression expected" where none is before the end,
  "';' expected" after it, E2066 for a second number without a semicolon before it; the method is virtual: abstract and
  final taken after it, static and inline refused (E2376 twice, the method then left without its body, E2065; E2425), a
  descendant's method of its name not virtual E2037. Where dcc64 does not take message (after virtual), message begins a
  field (E2169), the token after its semicolon no second constant: a number "'END' expected", an identifier another
  field's name ("Type expected" at the end after it). The message before the second constant is an integer constant as
  it, and so is a class's message (E2010). Written for these checks. }

{$APPTYPE CONSOLE}

const
  C = 3;

var
  G: Integer;

type
  TSum = object
    procedure M(var Msg); message 5; 6 + 1;
  end;

  TConst = object
    procedure M(var Msg); message 5; C;
  end;

  TChar = object
    procedure M(var Msg); message 5; 'a';
  end;

  TUndeclared = object
    procedure M(var Msg); message 5; Nope;
  end;

  TVariable = object
    procedure M(var Msg); message 5; G;
  end;

  TNegative = object
    procedure M(var Msg); message 5; -1;
  end;

  TWide = object
    procedure M(var Msg); message 5; $7FFFFFFFFF;
  end;

  TBoolean = object
    procedure M(var Msg); message 5; True;
  end;

  TCardinal = object
    procedure M(var Msg); message 5; 3000000000;
  end;

  TTypedCardinal = object
    procedure M(var Msg); message 5; Cardinal(5);
  end;

  TTypedInt64 = object
    procedure M(var Msg); message 5; Int64(5);
  end;

  TNoSecond = object
    procedure M(var Msg); message 5;
  end;

  TNoSemicolon = object
    procedure M(var Msg); message 5 6;
  end;

  TNoSecondSemicolon = object
    procedure M(var Msg); message 5; 6
  end;

  TFieldAfter = object
    procedure M(var Msg); message 5; 6;
    X: Integer;
  end;

  TMethodAfter = object
    X: Integer;
    procedure M(var Msg); message 5; 6;
    procedure N;
  end;

  TBase = object
    procedure M(var Msg); message 5; 6;
  end;

  TStaticAgain = object(TBase)
    procedure M(var Msg);
  end;

  TAfterVirtual = object
    procedure M(var Msg); virtual; message 5; 6;
  end;

  TNamedAfterVirtual = object
    procedure M(var Msg); virtual; message 5; C;
  end;

  TEndAfterVirtual = object
    procedure M(var Msg); virtual; message 5;
  end;

  TAbstract = object
    procedure M(var Msg); message 5; 6; abstract;
  end;

  TFinal = object
    procedure M(var Msg); message 5; 6; final;
  end;

  TStatic = object
    procedure M(var Msg); message 5; 6; static;
  end;

  TConvention = object
    procedure M(var Msg); message 5; 6; stdcall;
  end;

  THint = object
    procedure M(var Msg); message 5; 6; deprecated;
  end;

  TInline = object
    procedure M(var Msg); message 5; 6; inline;
  end;

  TOverload = object
    procedure M(var Msg); overload; message 5; 6;
    procedure M(A, B: Integer); overload;
  end;

  TFirstChar = object
    procedure M(var Msg); message 'a'; 6;
  end;

  TFirstWide = object
    procedure M(var Msg); message $7FFFFFFFFF; 6;
  end;

  TClassChar = class
    procedure M(var Msg); message 'a';
  end;

  TClassWide = class
    procedure M(var Msg); message $7FFFFFFFFF;
  end;

  TClassBoolean = class
    procedure M(var Msg); message True;
  end;

procedure TSum.M(var Msg); begin end;
procedure TConst.M(var Msg); begin end;
procedure TChar.M(var Msg); begin end;
procedure TUndeclared.M(var Msg); begin end;
procedure TVariable.M(var Msg); begin end;
procedure TNegative.M(var Msg); begin end;
procedure TWide.M(var Msg); begin end;
procedure TBoolean.M(var Msg); begin end;
procedure TCardinal.M(var Msg); begin end;
procedure TTypedCardinal.M(var Msg); begin end;
procedure TTypedInt64.M(var Msg); begin end;
procedure TNoSecond.M(var Msg); begin end;
procedure TNoSemicolon.M(var Msg); begin end;
procedure TNoSecondSemicolon.M(var Msg); begin end;
procedure TFieldAfter.M(var Msg); begin end;
procedure TMethodAfter.M(var Msg); begin end;
procedure TMethodAfter.N; begin end;
procedure TBase.M(var Msg); begin end;
procedure TStaticAgain.M(var Msg); begin end;
procedure TAfterVirtual.M(var Msg); begin end;
procedure TNamedAfterVirtual.M(var Msg); begin end;
procedure TEndAfterVirtual.M(var Msg); begin end;
procedure TFinal.M(var Msg); begin end;
procedure TConvention.M(var Msg); begin end;
procedure THint.M(var Msg); begin end;
procedure TInline.M(var Msg); begin end;
procedure TOverload.M(var Msg); begin end;
procedure TOverload.M(A, B: Integer); begin end;
procedure TFirstChar.M(var Msg); begin end;
procedure TFirstWide.M(var Msg); begin end;
procedure TClassChar.M(var Msg); begin end;
procedure TClassWide.M(var Msg); begin end;
procedure TClassBoolean.M(var Msg); begin end;

begin
end.
