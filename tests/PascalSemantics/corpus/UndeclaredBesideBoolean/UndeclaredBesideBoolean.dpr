program UndeclaredBesideBoolean;

{ A name no scope declares in a constant's value beside a Boolean or nil, or in is or as, which dcc64 37.0 takes as
  an Integer (TO-DO-PAS "Native Pascal: dcc64's E2015 for an Undeclared Name Beside a Boolean, nil, is or as in a
  Constant's Value", its probes): E2015 after its E2003, at the token after the operation, with nil by any operator,
  with a Boolean by and, or, xor and in, and for is or as after it, each of a chain; none in parentheses, nor with a
  Boolean by =, < or +. Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

const
  C1 = Y1 = True                                       ;
  C2 = Y2 < False                                      ;
  C3 = Y3 + True                                       ;
  C4 = Y4 xor False                                    ;
  C5 = nil <> Y5                                       ;
  C6 = (Y6 or True)                                    ;
  C7 = Y7 or True or False                             ;
  C8 = True or Y8 or False                             ;
  C9 = not (Y9 or True)                                ;
  C10: Boolean = Y10 or True                           ;
  C11: TObject = Y11 as TObject                        ;
  C12 = Y12 * nil                                      ;
  C13 = Y13 in [True]                                  ;
  C14 = True in Y14                                    ;
  C15 = Y15 is TObject is TObject                      ;
  C16 = Ord(Y16 or True)                               ;
  C17 = Y17 div nil                                    ;
  C18 =
    Y18
    or
    True
    ;
  C19 =
    (Y19 or True)
    +
    1
    ;
  B = True;
  C20 = B and Y20                                      ;
  C21 = Y21 + nil                                      ;
  C22 = Y22 is TObject                                 ;

var
  V1: Boolean = Y23 or True                            ;

begin
end.
