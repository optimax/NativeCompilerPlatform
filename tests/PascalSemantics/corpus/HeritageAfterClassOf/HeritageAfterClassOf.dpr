program HeritageAfterClassOf;

{$APPTYPE CONSOLE}

// The binding errors dcc64 37.0 reports after a class of section's refused dot, and a class's or an interface's
// heritage of a type of the wrong kind: E2021 where a class's first type is no class, E2205 where a later one or an
// interface's is no interface, E2004 for a later declaration of the name after the dot.

const
  K = 1;

var
  G: Integer;

type
  TG0 = class of TObject;
  TRec = record end;
  IX = interface end;
  TH0 = class(TG0) end;
  TH1 = class(Integer) end;
  TH2 = class(TRec) end;
  TH3 = class(TObject, Integer) end;
  TH4 = class(TInterfacedObject, TG0) end;
  TH5 = class(TInterfacedObject, IX, TRec) end;
  IY = interface(TObject) end;
  IZ = interface(TG0) end;

type
  TN = class of TLater.Foo;
  TLater = class end;

type
  TM = class of TRec2.Foo;
  TRec2 = record end;

type
  TR = class of TObject.Foo;
  TS = class(TR) end;
  TT = class(TR) end;
  Foo = Integer;

type
  T1 = class of K.Foo;

type
  T2 = class of G.Foo;

type
  T3 = class of System.TObject.Foo;

type
  T4 = class of TGone;

type
  T5 = class of TLast.Foo;
  TLast = record end;
  T6 = class of TLast;

var
  I: Integer;

begin
  I := 'a';
end.
