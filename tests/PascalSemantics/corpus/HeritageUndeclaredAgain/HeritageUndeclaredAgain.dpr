program HeritageUndeclaredAgain;

{ A name no scope declares named again as a type, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: E2005 for an
  Undeclared Identifier Named Again in a Class's Heritage, as dcc64"): E2003 the first time; then in a class's, an
  interface's, an old-style object type's or a helper's heritage, or as a helper's extended type, E2005 "'IMissing' is not
  a type identifier" (a class helper's E2021 at the token after it too, after E2003 as well); a variable's type and a type
  argument in a heritage E2007; a pointer's target and a class reference's class nothing. A class's heritage after a name's
  E2003 there reports nothing more on the line, two names reported before each their E2005. }

{$APPTYPE CONSOLE}

type
  IGen<T> = interface
  end;
  TBase = class
  end;
  TOne = class(TBase, IMissing)
  end;
  TTwo = class(TBase, IMissing)
  end;
  TThree = class(TMissing)
  end;
  TFour = class(TMissing)
  end;
  IOne = interface(IGone)
  end;
  ITwo = interface(IGone)
  end;
  TFive = class(TBase, IGone)
  end;
  TSix = class(TLost, IMissing)
  end;
  TSeven = class(TLost, IMissing, IGone)
  end;
  THelpFirst = class helper for TNever
  end;
  TRecHelpFirst = record helper for TNeverRec
  end;

var
  V: TVague;
  W: TVague;

type
  TEight = class(TVague)
  end;
  TNine = class(TBase, TVague)
  end;
  TTen = class(TInterfacedObject, IGen<TVague>)
  end;
  THelp = class helper for TVague
  end;
  THelpMember = class helper for TVague
    procedure Foo;
  end;
  TRecHelp = record helper for TVague
  end;
  TBaseHelper = class helper for TObject
  end;
  THelpHeritage = class helper (TVague) for TObject
  end;
  TObj = object(TVague)
  end;
  TMeta = class of TVague;
  PVague = ^TVague;
  TArr = array of TVague;

procedure THelpMember.Foo;
begin
end;

begin
end.
