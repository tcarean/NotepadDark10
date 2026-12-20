# 0048. A save that would write more than 4 GiB is refused, with string 7

Date: 2026-12-20
Status: accepted 2026-12-20

## Context

R-052 opens files of up to 4 GiB and refuses an edit that would make the text larger in its
encoding. It said nothing of a save in another encoding, which can make the file larger too: a
2.5 GiB log in UTF-8, all ASCII, is 5 GiB in UTF-16. The code review of stage 04 found that such a
save wrote a file the program then refuses to open, and that every character typed after it was
refused. The owner took the recommendation, in chat on 2026-12-20.

## Decision

A save whose file would be larger than 4 GiB, its byte order mark included, writes nothing and
shows string 7, as an edit that is too large does. The text keeps its changes and its `*`.

## Alternatives rejected

- **Writing the file all the same.** Notepad Dark could not open its own file again, and the window
  would take no more typing.
- **String 14, as for any save that fails once the name is chosen (R-030).** It does not say that
  the size is the reason, and an edit over the same limit shows string 7.
- **String 8, as for a file too large to open.** It names a file that does not exist.

## Consequences

- It is part of the departure "a text no larger than 4 GiB (R-052)" of ADR 0042, not one more.
- A text of more than a third of the limit that is saved in another encoding may be encoded once
  more before it is written, to know its size.
- `R052_ASavePastTheLimit_WritesNothing` covers it, with a smaller limit.
