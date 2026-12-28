program DirectiveFieldReadOn;

{$APPTYPE CONSOLE}

// A method's directive that dcc64 37.0 does not take there, read as a field's name, and what follows it read as after
// names without their colon (TO-DO-PAS "Native Pascal: Type Expected After a Directive dcc64 Reads as a Field's Name, and
// a Message Method's Constants Read On"): E2169 at it; "Type expected" at the type's end or a property after its
// semicolon; a procedure after it the field's procedural type, its name E2070, the method not declared (E2003 at its
// implementation); a function E2023 at its name. One with an argument: E2029 at the argument, a method after its
// semicolon read as such, "Type expected" at the type's end where no semicolon is. An object type's virtual after its
// message's second constant is one; a class's message takes none. A string after a field's names starts no type.
// dcc64's lines. Written for these checks.

type
  TO1 = object
    procedure M(var Msg); message 5; 6; virtual;
  end;

  TO2 = object
    procedure M(var Msg); message 5; 6; virtual;
    procedure N;
  end;

  TC1 = class
    procedure M(var Msg); message 5; 6;
  end;

  TC2 = class
    procedure M(var Msg); message 5; 6;
    procedure N;
  end;

  TD1 = class
    procedure M; stdcall; overload;
  end;

  TD2 = class
    procedure M; stdcall; overload;
    procedure N;
  end;

  TD3 = class
    procedure M(var Msg); stdcall; message 5;
    procedure N;
  end;

  TD4 = class
    procedure M; stdcall; overload;
    function F: Integer;
  end;

  TD5 = class
    procedure M; stdcall; overload;
    property P: Integer read F;
    F: Integer;
  end;

  TD6 = class
    procedure M; virtual; abstract; deprecated 'x'
  end;

  TR1 = record
    procedure M; inline; overload;
  end;

  TF1 = class
    Y 'a'
  end;

  TF2 = class
    X 5;
    procedure N;
  end;

procedure TO1.M(var Msg); begin end;
procedure TO2.M(var Msg); begin end;
procedure TO2.N; begin end;
procedure TC1.M(var Msg); begin end;
procedure TC2.M(var Msg); begin end;
procedure TC2.N; begin end;
procedure TD1.M; begin end;
procedure TD2.M; begin end;
procedure TD2.N; begin end;
procedure TD3.M(var Msg); begin end;
procedure TD3.N; begin end;
procedure TD4.M; begin end;
procedure TD5.M; begin end;
procedure TR1.M; begin end;
procedure TF2.N; begin end;

begin
end.
