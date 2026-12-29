# UI Rewrite

This document serves to temporarily capture the state and intent of the UI rewrite. It has been a significant effort with many lessons learned.

Basemix is presently being rewritten to serve a native UI rather than a blazor hybrid one. The rationale is manyfold and this list does not capture everything but:

1. I don't particularly think the current bootstrap UI looks good
2. Reduce dependencies on web views - ideally eliminating and theoretically producing a leaner and snappier app
3. Lean on native controls and experiences a bit more
4. Reduce the feel that you're just using a web browser
5. Reduce need for odd browser logic/workarounds in what is not a website - no JSRuntime navigation hacks, no need to embed images as data URIs

The move from HTML/CSS to XAML is not a big factor for me as I have a lot of history and experience with both technologies and there is no particular advantage to one or the other for my needs.

The app originally was not written with native controls as they were absolutely not fit for purpose on MacOS at the time the application was created. Time has passed, the MAUI framework has matured, it is snappier and happier.

## Strategy

The strategy is as follows:

1. Deliver BOTH uis on all platforms, mark the native one as experimental, encourage testers
2. After a period of time, make the experimental UI the default
3. After a bit more time, deprecate the old UI

To serve this strategy, choices have been made to try and share logic across both UIs as "ViewModels" which aren't quite serving the best needs they could and are increasing amounts of boilerplate - the native UI has far too much codebehind which I would prefer to move into the VM but would maybe affect the blazor UI too much. Nonetheless, this can happen in time.