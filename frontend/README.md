# Frontend integration

The frontend is a static HTML application. Serve the `frontend` directory over
HTTP rather than opening pages with `file://`; the pages use browser storage and
the backend API.

## API origin

When served at `http://localhost:3000`, the shared client in
`js/circuforge.js` calls the local backend at
`http://localhost:5000/api/v1`. The backend must run in the `Development`
environment to use its local-development CORS policy. On other origins, the
client defaults to `/api/v1`, which assumes the frontend and API are exposed
from one origin (typically through a reverse proxy).

For a different API origin, set `window.CIRCUFORGE_API_BASE` or add this meta
element to each HTML page before the shared client script:

```html
<meta name="circuforge-api-base" content="https://api.example.com/api/v1">
```

Production API origins must also be listed in the backend's
`Cors:AllowedOrigins` configuration. Do not put credentials or tokens in this
configuration.

## Authentication and authorization

Login, session renewal, and password recovery use the backend `/auth/login`,
`/auth/refresh`, `/auth/me`, `/auth/logout`, `/auth/forgot-password`, and
`/auth/reset-password` endpoints. Access and refresh tokens are held in
`sessionStorage` for the current browser tab; the client rotates refresh tokens
after an unauthorized response and revokes the refresh session on logout.
Remember-me stores only the email address, not credentials.

Private pages declare their allowed backend roles on the shared client script.
These checks improve navigation and user feedback only; backend authorization
policies remain authoritative for every protected API request.

## Shared interface and loading feedback

The shared client loads `css/circuforge-ui.css` on application pages, and the
public landing page links it directly. It provides consistent form, card, table,
navigation, focus, and reduced-motion styling, plus an indeterminate progress
bar for API requests and animated indicators for loading status messages.
The interface supports light and dark themes, follows the operating-system
preference until a user chooses a mode, and stores that choice for later visits.
Industry navigation and action icons are rendered as consistent inline vectors,
and status banners use theme-aware colors and loading indicators.
The Government portal uses shared route-scoped typography and spacing. Admin
analytics reads its live snapshot from the Government dashboard API, including
industry, circularity, material-flow, and compliance data; it does not invent
historical trends when the API does not provide them.
Industry ESG data is presented as labeled actual-versus-target metrics; JSON
downloads remain available only through the explicit profile export action.

## Public registration

The registration form loads its allowed sectors from
`GET /api/v1/registrations/sectors`, submits the backend registration DTO, and
uploads selected supporting documents through the credential-protected
registration document API. The application reference and one-time tracking
secret are returned for the applicant to save; the secret is not persisted by
the frontend. Sector availability is limited to the Paper and Sugar sectors
accepted by the current backend registration workflow.

The public password-recovery endpoint provides administrator contact guidance;
reset codes are issued by authorized administrators and can be redeemed on the
recovery page.
