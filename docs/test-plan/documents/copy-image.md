# Copy image tests

For TEST-PLAN-1.0.md, area IMG. Ten cases. Open this file in the formatted view, from
the folder it sits in: cases 3 to 7 and 9 are files in `copy-image/` beside it. The
pictures were drawn for these tests:

- `opaque.png`: 160 × 80 pixels, blue, with a white diagonal band and an orange square
  in the top left corner.
- `transparent.png`: 96 × 96 pixels, a red disc in a half-transparent blue ring, with
  nothing (fully transparent) in the corners.
- `sized.svg`: an SVG 200 × 100 in size, green with a yellow disc and the word SVG.
- `unsized.svg`: an SVG with no size of its own, a purple disc with a white square.
- `animated.gif`: 64 × 64 pixels, red for a second, then blue for a second, over and
  over.

**1** An embedded PNG (`opaque.png`, written into this file):

![embedded opaque](data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAKAAAABQCAYAAACeXX40AAABvUlEQVR4nO3YwU0DMRCG0VTCmZqoicIohw7gZECCkE121zPjeb/03W3rnXx5f336OLPnlzfpahcAFRmACg1AhQagQgNQoQGo0ABUaAAqtNMBjkVfVDmbBhBE/dV0gCDqZ2EAQVQKgCD2Lg1AEHuWDiCIvZryD7hn0Q+kBQCOQFQoQBCVAiCISgEQRKUACGLfUgEEsV8pAYLYp0v0AbYE4rqVADgCcb1KARyBuE4lAY5ArF9pgCMQ67YEwBGI9VoK4AjEOi0JcARi/pYGOAIxby0AjkDMVyuAIxDz1BLgCMT4WgMcgRgXgD8CcX4A/hGI8wLwn0A8PwA3BOJ5AXhHIB4fgA8E4nEBuCMQ9wfgAYH4eAAeGIj3B+AJgbg9AE8MxNsBOCEQrwfgxED8HYABgfgdgIGBCGCKOkMEMFEdIQKYsE4QAUxcB4gAFmhliAAWakWIABZsJYgAFm4FiAAuUGWIAC5URYgALlgliAAuXAWIADYoM0QAG5URIoANywQRwMZlgAigQiECqK8iIAKoX82ECKCuNgMigLrZmRAB1ObOgAig7u5IiADq4Y6ACKB2t2cA6rAAVIoAVIq27BPIqKccWJSJZQAAAABJRU5ErkJggg==)

**2** An embedded transparent PNG (`transparent.png`, written into this file):

![embedded transparent](data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAGAAAABgCAYAAADimHc4AAABy0lEQVR4nO3UQW4CMRQEUU7COkfMMgflLomEEokgBNhju/u7qyWvGdeb4XRijDHGGGOMMdOdPy9fLUf9vKXXGhuUAZsVHYwXWx0eiN+pw8dCqEPHQqjDRkOoY8YiqANGQ6ijRSPMinA5f3y/c6IRFMFXgqj7Pp1T9JkY6s4P5x5+NIS6979VCj8SQt39usrxt0CoHH4EBPFTEXaMXwph1/i9CMRPQkiI34NgFz8NYAlCUny7ryAxvhUCAEKA5PgWCAAUAVBHckGQxAdgEgIARQDUcdwQAABgz7MUgP//foAhCMQXfwUAAGB5AAAAAAAAAAAAAAAAAIAshJYmhwH4CoRvPwAAWB5bgASE5f//ABgAtCCoA7kADI3fArAzguztB8AAIB1BHh8AA4BUBJv4rQA7ILTedzpAK4I64FZvfw9AZQTLtz8FwTp+D0AlhJ67LQfYFaFM/B0RysXvBXCDOHIHdf/rKiOUj/+3IxdRQBx9XnXvhzt6qRUQI55R3fnpRlxwNMbIZ1L3fWsjL9wDMuv31V2bNiuC6qh7dk0dLTr+7dQBY8PfTh0zOv7t1GFjw99PHTo2/P0IbzLCG43ohiM2Y4wxxhhjbJf9AAjeNs3i1+KVAAAAAElFTkSuQmCC)

**3** A linked PNG:

![linked opaque](copy-image/opaque.png)

**4** A linked transparent PNG:

![linked transparent](copy-image/transparent.png)

**5** A linked SVG with a size of its own (200 × 100):

![linked sized svg](copy-image/sized.svg)

**6** A linked SVG with no size of its own, shown at 300 × 300:

<img src="copy-image/unsized.svg" alt="linked unsized svg" width="300" height="300" />

**7** A linked animated GIF:

![linked animated gif](copy-image/animated.gif)

**8** A picture from the web (the Markdown Midget mascot on GitHub; it needs a network
connection to show):

![remote mascot](https://raw.githubusercontent.com/FuncularLabs/MarkdownMidget/master/art/midget-64.png)

**9** A broken picture (`copy-image/missing.png` doesn't exist):

![broken](copy-image/missing.png)

**10** The embedded PNG of case 1, shown at twice its size (320 × 160):

<img src="data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAKAAAABQCAYAAACeXX40AAABvUlEQVR4nO3YwU0DMRCG0VTCmZqoicIohw7gZECCkE121zPjeb/03W3rnXx5f336OLPnlzfpahcAFRmACg1AhQagQgNQoQGo0ABUaAAqtNMBjkVfVDmbBhBE/dV0gCDqZ2EAQVQKgCD2Lg1AEHuWDiCIvZryD7hn0Q+kBQCOQFQoQBCVAiCISgEQRKUACGLfUgEEsV8pAYLYp0v0AbYE4rqVADgCcb1KARyBuE4lAY5ArF9pgCMQ67YEwBGI9VoK4AjEOi0JcARi/pYGOAIxby0AjkDMVyuAIxDz1BLgCMT4WgMcgRgXgD8CcX4A/hGI8wLwn0A8PwA3BOJ5AXhHIB4fgA8E4nEBuCMQ9wfgAYH4eAAeGIj3B+AJgbg9AE8MxNsBOCEQrwfgxED8HYABgfgdgIGBCGCKOkMEMFEdIQKYsE4QAUxcB4gAFmhliAAWakWIABZsJYgAFm4FiAAuUGWIAC5URYgALlgliAAuXAWIADYoM0QAG5URIoANywQRwMZlgAigQiECqK8iIAKoX82ECKCuNgMigLrZmRAB1ObOgAig7u5IiADq4Y6ACKB2t2cA6rAAVIoAVIq27BPIqKccWJSJZQAAAABJRU5ErkJggg==" alt="embedded opaque, shown larger" width="320" height="160" />
