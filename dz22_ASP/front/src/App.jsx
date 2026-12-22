import { useState, useEffect, useCallback } from "react";
import "./App.css";

const API_URL = "https://localhost:7184/api";

const TIER_ORDER = {
  Free: 0,
  Standard: 1,
  Premium: 2,
};

function normalizeTier(tier) {
  if (tier === 0 || tier === "0" || tier === "Free") return "Free";
  if (tier === 1 || tier === "1" || tier === "Standard") return "Standard";
  if (tier === 2 || tier === "2" || tier === "Premium") return "Premium";
  return tier || "Free";
}

function parseJwt(token) {
  try {
    const base64Url = token.split(".")[1];
    const base64 = base64Url.replace(/-/g, "+").replace(/_/g, "/");
    const jsonPayload = decodeURIComponent(
      atob(base64)
        .split("")
        .map((c) => "%" + ("00" + c.charCodeAt(0).toString(16)).slice(-2))
        .join("")
    );
    const payload = JSON.parse(jsonPayload);
    return {
      id: payload.sub || "",
      email: payload.email || "",
      uniqueName: payload.unique_name || "",
      role:
        payload.role ||
        payload["http://schemas.microsoft.com/ws/2008/06/identity/claims/role"] ||
        "User",
    };
  } catch {
    return { id: "", email: "", uniqueName: "", role: "User" };
  }
}

function formatSessionDateTime(isoString) {
  const match = String(isoString || "").match(
    /^(\d{4})-(\d{2})-(\d{2})T(\d{2}):(\d{2})/
  );
  if (!match) return { date: String(isoString || "—"), time: "" };
  const [, year, month, day, hour, minute] = match;
  return { date: `${day}.${month}.${year}`, time: `${hour}:${minute}` };
}

function toDateTimeLocal(isoString) {
  const match = String(isoString || "").match(
    /^(\d{4}-\d{2}-\d{2}T\d{2}:\d{2})/
  );
  return match ? match[1] : "";
}

function fromDateTimeLocal(value) {
  if (!value) return "0001-01-01T00:00:00";
  return value.length === 16 ? `${value}:00` : value;
}

function defaultTomorrowDateTime() {
  const dt = new Date(Date.now() + 24 * 60 * 60 * 1000);
  const pad = (n) => String(n).padStart(2, "0");
  return `${dt.getFullYear()}-${pad(dt.getMonth() + 1)}-${pad(dt.getDate())}T18:00`;
}

function getMovieIdFromHash() {
  const match = window.location.hash.match(/^#movie\/(\d+)$/);
  return match ? Number(match[1]) : null;
}

function clearViewHash() {
  if (
    window.location.hash === "#schedule" ||
    /^#movie\/\d+$/.test(window.location.hash)
  ) {
    window.history.replaceState(
      null,
      "",
      window.location.pathname + window.location.search
    );
  }
}

function extractFieldErrors(data) {
  const fieldErrors = {};

  if (Array.isArray(data)) {
    for (const item of data) {
      const prop = item?.propertyName || item?.PropertyName;
      const errMsg = item?.errorMessage || item?.ErrorMessage;
      if (!prop || !errMsg) continue;
      const key = String(prop).replace(/^\$\./, "").toLowerCase();
      fieldErrors[key] = fieldErrors[key]
        ? `${fieldErrors[key]} ${errMsg}`
        : errMsg;
    }
    return fieldErrors;
  }

  if (data?.errors && typeof data.errors === "object" && !Array.isArray(data.errors)) {
    for (const [rawKey, val] of Object.entries(data.errors)) {
      const key = String(rawKey).replace(/^\$\./, "").toLowerCase();
      const text = Array.isArray(val) ? val.join(" ") : String(val);
      if (!text) continue;
      fieldErrors[key] = fieldErrors[key] ? `${fieldErrors[key]} ${text}` : text;
    }
  }

  return fieldErrors;
}

function getFieldError(errors, fieldName) {
  return errors?.[String(fieldName).toLowerCase()] || "";
}

function clearFieldError(setter, fieldName) {
  const key = String(fieldName).toLowerCase();
  setter((prev) => {
    if (!prev[key]) return prev;
    const next = { ...prev };
    delete next[key];
    return next;
  });
}

function toNumberOrZero(rawValue) {
  const trimmed = String(rawValue ?? "").trim();
  if (trimmed === "") return 0;
  const parsed = Number(trimmed);
  return Number.isNaN(parsed) ? 0 : parsed;
}

function createInitialAddMovieForm() {
  return {
    title: "",
    genre: "",
    releaseYear: "2026",
    durationMinutes: "90",
    rating: "8.5",
    country: "",
    requiredTier: "Free",
    posterUrl: "",
    filmUrl: "",
    shortDescription: "",
    description: "",
    publishNow: true,
  };
}

function buildEditMovieForm(movie) {
  return {
    title: movie?.title ?? "",
    durationMinutes:
      movie?.durationMinutes !== undefined && movie?.durationMinutes !== null
        ? String(movie.durationMinutes)
        : "",
    shortDescription: movie?.shortDescription ?? "",
    description: movie?.description ?? "",
    genre: movie?.genre ?? "",
    releaseYear:
      movie?.releaseYear !== undefined && movie?.releaseYear !== null
        ? String(movie.releaseYear)
        : "",
    rating:
      movie?.rating !== undefined && movie?.rating !== null
        ? String(movie.rating)
        : "",
    country: movie?.country ?? "",
    posterUrl: movie?.posterUrl ?? "",
    filmUrl: movie?.filmUrl ?? "",
  };
}

let refreshPromise = null;

async function refreshSession() {
  if (refreshPromise) return refreshPromise;

  refreshPromise = (async () => {
    const saved = JSON.parse(localStorage.getItem("auth") || "null");
    if (!saved?.refreshToken) return null;

    const res = await fetch(`${API_URL}/User/refresh-token`, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ refreshToken: saved.refreshToken }),
    });

    if (!res.ok) {
      localStorage.removeItem("auth");
      return null;
    }

    const data = await res.json();
    const claims = parseJwt(data.accessToken);
    const updated = {
      ...saved,
      ...data,
      ...claims,
      email: claims.email || saved.email,
    };
    localStorage.setItem("auth", JSON.stringify(updated));
    return updated;
  })().finally(() => {
    refreshPromise = null;
  });

  return refreshPromise;
}

async function api(path, method = "GET", body = null, retry = true) {
  const auth = JSON.parse(localStorage.getItem("auth") || "null");
  const headers = {};
  if (body) headers["Content-Type"] = "application/json";
  if (auth?.accessToken) headers["Authorization"] = `Bearer ${auth.accessToken}`;

  const res = await fetch(`${API_URL}${path}`, {
    method,
    headers,
    body: body ? JSON.stringify(body) : null,
  });

  if (res.status === 401 && retry && auth?.refreshToken && !path.startsWith("/User/")) {
    const refreshed = await refreshSession();
    if (refreshed) {
      return api(path, method, body, false);
    }
    window.dispatchEvent(new Event("auth-expired"));
  }

  const text = await res.text();
  let data;
  try {
    data = JSON.parse(text);
  } catch {
    data = text;
  }

  if (!res.ok) {
    const fieldErrors = extractFieldErrors(data);
    const msg = Array.isArray(data)
      ? data.map((e) => e.errorMessage || e.ErrorMessage).filter(Boolean).join(" | ")
      : data?.errors && typeof data.errors === "object"
      ? Object.values(data.errors).flat().join(" | ")
      : data?.message
      ? data.message
      : typeof data === "string" && data
      ? data
      : `Error ${res.status}`;

    const error = new Error(
      res.status === 404 && msg
        ? msg
        : msg.startsWith("Error ")
        ? msg
        : `HTTP ${res.status}: ${msg}`
    );
    error.status = res.status;
    error.fieldErrors = fieldErrors;
    throw error;
  }
  return data;
}

const INITIAL_FILTERS = {
  key: "",
  name: "",
  genre: "",
  year: "",
  country: "",
};

const INITIAL_SESSION_FILTERS = {
  date: "",
  maxPrice: "",
  movieId: "",
};

function createInitialSessionForm(movieId = "") {
  return {
    movieId: movieId ? String(movieId) : "",
    startsAt: defaultTomorrowDateTime(),
    hallName: "",
    price: "",
    availableSeats: "",
  };
}

function formatSuggestionDate(isoString) {
  const match = String(isoString || "").match(/^(\d{4})-(\d{2})-(\d{2})/);
  if (!match) return String(isoString || "—");
  const [, year, month, day] = match;
  return `${day}.${month}.${year}`;
}

function MovieSuggestions({ api, canManageCatalog, showAlert }) {
  const [suggestions, setSuggestions] = useState([]);
  const [loading, setLoading] = useState(false);
  const [title, setTitle] = useState("");
  const [saving, setSaving] = useState(false);
  const [updatingId, setUpdatingId] = useState(null);

  const loadSuggestions = useCallback(async () => {
    setLoading(true);
    try {
      const endpoint = canManageCatalog ? "/MovieSuggestions" : "/MovieSuggestions/my";
      const res = await api(endpoint);
      setSuggestions(Array.isArray(res) ? res : []);
    } catch (err) {
      showAlert("error", err.message, true);
    } finally {
      setLoading(false);
    }
  }, [api, canManageCatalog, showAlert]);

  useEffect(() => {
    loadSuggestions();
  }, [loadSuggestions]);

  const handleSubmit = async (e) => {
    e.preventDefault();
    setSaving(true);
    try {
      await api("/MovieSuggestions", "POST", { title });
      setTitle("");
      showAlert("success", "Movie suggestion submitted (Pending).", true);
      await loadSuggestions();
    } catch (err) {
      showAlert("error", err.message, true);
    } finally {
      setSaving(false);
    }
  };

  const handleDecision = async (id, status) => {
    setUpdatingId(id);
    try {
      await api(`/MovieSuggestions/${id}/status`, "PUT", { status });
      showAlert("success", `Suggestion #${id} marked as ${status}.`, true);
      await loadSuggestions();
    } catch (err) {
      showAlert("error", err.message, true);
    } finally {
      setUpdatingId(null);
    }
  };

  return (
    <div className="schedule-section">
      <div className="schedule-header">
        <h2 className="auth-title schedule-title">MOVIE SUGGESTIONS</h2>
        <div className="schedule-meta-badges">
          <span className="meta-pill">
            {canManageCatalog ? "View: All Suggestions" : "View: My Suggestions"}
          </span>
        </div>
      </div>

      {!canManageCatalog && (
        <form
          onSubmit={handleSubmit}
          className="add-film-form suggestion-form"
          noValidate
        >
          <input
            type="text"
            placeholder="Suggest a movie title (2–100 chars)"
            value={title}
            onChange={(e) => setTitle(e.target.value)}
          />
          <button type="submit" className="btn-primary" disabled={saving}>
            {saving ? "Sending..." : "Submit Suggestion"}
          </button>
        </form>
      )}

      {loading ? (
        <p>Loading suggestions...</p>
      ) : suggestions.length === 0 ? (
        <p>No movie suggestions yet.</p>
      ) : (
        <div className="schedule-table-wrap">
          <table className="schedule-table">
            <thead>
              <tr>
                <th>#</th>
                <th>Title</th>
                {canManageCatalog && <th>Suggested By</th>}
                <th>Status</th>
                <th>Created (UTC)</th>
                {canManageCatalog && <th>Decision</th>}
              </tr>
            </thead>
            <tbody>
              {suggestions.map((s) => (
                <tr key={s.id}>
                  <td>{s.id}</td>
                  <td>{s.title}</td>
                  {canManageCatalog && <td>{s.createdByUserName || "—"}</td>}
                  <td>
                    <span className={`suggestion-status status-${String(s.status).toLowerCase()}`}>
                      {s.status}
                    </span>
                  </td>
                  <td>{formatSuggestionDate(s.createdAtUtc)}</td>
                  {canManageCatalog && (
                    <td>
                      {s.status === "Pending" ? (
                        <div className="session-row-actions">
                          <button
                            type="button"
                            className="btn-primary btn-session-sm"
                            disabled={updatingId === s.id}
                            onClick={() => handleDecision(s.id, "Approved")}
                          >
                            Approve
                          </button>
                          <button
                            type="button"
                            className="btn-remove btn-session-sm"
                            disabled={updatingId === s.id}
                            onClick={() => handleDecision(s.id, "Rejected")}
                          >
                            Reject
                          </button>
                        </div>
                      ) : (
                        <span className="suggestion-decided-text">
                          Decided{s.reviewedByUserName ? ` by ${s.reviewedByUserName}` : ""}
                        </span>
                      )}
                    </td>
                  )}
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </div>
  );
}

function AdminPanel({ api, currentUserId, showAlert }) {
  const [users, setUsers] = useState([]);
  const [loading, setLoading] = useState(false);
  const [searchQuery, setSearchQuery] = useState("");
  const [selectedUser, setSelectedUser] = useState(null);
  const [roleChoices, setRoleChoices] = useState({});
  const [busyUserId, setBusyUserId] = useState(null);

  const loadUsers = useCallback(async (query = "") => {
    setLoading(true);
    try {
      const q = query.trim();
      const endpoint = q
        ? `/Admin/users/search?query=${encodeURIComponent(q)}`
        : "/Admin/users";
      const res = await api(endpoint);
      setUsers(Array.isArray(res) ? res : []);
    } catch (err) {
      showAlert("error", err.message, true);
    } finally {
      setLoading(false);
    }
  }, [api, showAlert]);

  useEffect(() => {
    loadUsers();
  }, [loadUsers]);

  const handleSearch = (e) => {
    e.preventDefault();
    loadUsers(searchQuery);
  };

  const handleReset = () => {
    setSearchQuery("");
    loadUsers("");
  };

  const handleViewUser = async (id) => {
    try {
      const info = await api(`/Admin/users/${encodeURIComponent(id)}`);
      setSelectedUser(info);
    } catch (err) {
      showAlert("error", err.message, true);
    }
  };

  const handleAddRole = async (id) => {
    const roleName = roleChoices[id] || "Manager";
    setBusyUserId(id);
    try {
      await api(`/Admin/users/${encodeURIComponent(id)}/roles`, "POST", { roleName });
      showAlert("success", `Role "${roleName}" assigned.`, true);
      await loadUsers(searchQuery);
      if (selectedUser?.id === id) {
        await handleViewUser(id);
      }
    } catch (err) {
      showAlert("error", err.message, true);
    } finally {
      setBusyUserId(null);
    }
  };

  const handleRemoveRole = async (id, roleName) => {
    setBusyUserId(id);
    try {
      await api(
        `/Admin/users/${encodeURIComponent(id)}/roles/${encodeURIComponent(roleName)}`,
        "DELETE"
      );
      showAlert("success", `Role "${roleName}" removed.`, true);
      await loadUsers(searchQuery);
      if (selectedUser?.id === id) {
        await handleViewUser(id);
      }
    } catch (err) {
      showAlert("error", err.message, true);
    } finally {
      setBusyUserId(null);
    }
  };

  const handleLock = async (id, days = 7) => {
    setBusyUserId(id);
    try {
      await api(`/Admin/users/${encodeURIComponent(id)}/lock?days=${days}`, "PUT");
      showAlert("success", `User locked for ${days} days.`, true);
      await loadUsers(searchQuery);
      if (selectedUser?.id === id) {
        await handleViewUser(id);
      }
    } catch (err) {
      showAlert("error", err.message, true);
    } finally {
      setBusyUserId(null);
    }
  };

  const handleUnlock = async (id) => {
    setBusyUserId(id);
    try {
      await api(`/Admin/users/${encodeURIComponent(id)}/unlock`, "PUT");
      showAlert("success", "User unlocked.", true);
      await loadUsers(searchQuery);
      if (selectedUser?.id === id) {
        await handleViewUser(id);
      }
    } catch (err) {
      showAlert("error", err.message, true);
    } finally {
      setBusyUserId(null);
    }
  };

  return (
    <div className="schedule-section">
      <div className="schedule-header">
        <h2 className="auth-title schedule-title">ADMIN PANEL</h2>
        <div className="schedule-meta-badges">
          <span className="meta-pill">Users: {users.length}</span>
        </div>
      </div>

      <form onSubmit={handleSearch} className="add-film-form admin-search-form">
        <input
          type="text"
          placeholder="Search by login, email or display name..."
          value={searchQuery}
          onChange={(e) => setSearchQuery(e.target.value)}
        />
        <button type="submit" className="btn-primary">Search</button>
        <button type="button" className="btn-secondary" onClick={handleReset}>
          Reset
        </button>
      </form>

      {selectedUser && (
        <div className="profile-info-card admin-user-details">
          <div className="admin-user-details-header">
            <h3>User Details</h3>
            <button
              type="button"
              className="btn-secondary btn-session-sm"
              onClick={() => setSelectedUser(null)}
            >
              Close
            </button>
          </div>
          <p><b>ID:</b> {selectedUser.id}</p>
          <p><b>Login:</b> {selectedUser.login || "—"}</p>
          <p><b>Email:</b> {selectedUser.email || "—"}</p>
          <p><b>Display Name:</b> {selectedUser.displayName || "—"}</p>
          <p><b>City:</b> {selectedUser.city || "—"}</p>
          <p><b>Favorite Genre:</b> {selectedUser.favoriteGenre || "—"}</p>
          <p><b>Phone:</b> {selectedUser.phoneNumber || "—"}</p>
          <p><b>Roles:</b> {selectedUser.roles?.join(", ") || "—"}</p>
          <p><b>Status:</b> {selectedUser.isLockedOut ? "Locked" : "Active"}</p>
        </div>
      )}

      {loading ? (
        <p>Loading users...</p>
      ) : users.length === 0 ? (
        <p>No users found.</p>
      ) : (
        <div className="schedule-table-wrap">
          <table className="schedule-table">
            <thead>
              <tr>
                <th>Login</th>
                <th>Email</th>
                <th>Display Name</th>
                <th>Roles</th>
                <th>Status</th>
                <th>Actions</th>
              </tr>
            </thead>
            <tbody>
              {users.map((u) => {
                const isSelf = u.id === currentUserId;
                return (
                  <tr key={u.id}>
                    <td>
                      <button
                        type="button"
                        className="session-movie-link"
                        onClick={() => handleViewUser(u.id)}
                      >
                        {u.login || "—"}
                      </button>
                    </td>
                    <td>{u.email || "—"}</td>
                    <td>{u.displayName || "—"}</td>
                    <td>
                      <div className="admin-roles-list">
                        {(u.roles || []).map((r) => (
                          <span key={r} className="admin-role-chip">
                            {r}
                            <button
                              type="button"
                              className="admin-role-remove"
                              title={`Remove ${r}`}
                              disabled={busyUserId === u.id}
                              onClick={() => handleRemoveRole(u.id, r)}
                            >
                              ×
                            </button>
                          </span>
                        ))}
                      </div>
                    </td>
                    <td>
                      <span
                        className={`suggestion-status ${
                          u.isLockedOut ? "status-rejected" : "status-approved"
                        }`}
                      >
                        {u.isLockedOut ? "Locked" : "Active"}
                      </span>
                    </td>
                    <td>
                      <div className="admin-row-actions">
                        <select
                          className="admin-role-select"
                          value={roleChoices[u.id] || "Manager"}
                          onChange={(e) =>
                            setRoleChoices((prev) => ({
                              ...prev,
                              [u.id]: e.target.value,
                            }))
                          }
                        >
                          <option value="User">User</option>
                          <option value="Manager">Manager</option>
                          <option value="Admin">Admin</option>
                        </select>
                        <button
                          type="button"
                          className="btn-primary btn-session-sm"
                          disabled={busyUserId === u.id}
                          onClick={() => handleAddRole(u.id)}
                        >
                          + Role
                        </button>
                        {u.isLockedOut ? (
                          <button
                            type="button"
                            className="btn-secondary btn-session-sm"
                            disabled={busyUserId === u.id}
                            onClick={() => handleUnlock(u.id)}
                          >
                            Unlock
                          </button>
                        ) : (
                          !isSelf && (
                            <button
                              type="button"
                              className="btn-remove btn-session-sm"
                              disabled={busyUserId === u.id}
                              onClick={() => handleLock(u.id, 7)}
                            >
                              Lock 7d
                            </button>
                          )
                        )}
                      </div>
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>
      )}
    </div>
  );
}

export default function App() {
  const [auth, setAuth] = useState(() => JSON.parse(localStorage.getItem("auth") || "null"));
  const [isReg, setIsReg] = useState(false);
  const [loginInput, setLoginInput] = useState("");
  const [msg, setMsg] = useState({ type: "", text: "" });

  // Movies & Search + Pagination
  const [movies, setMovies] = useState([]);
  const [allMoviesOptions, setAllMoviesOptions] = useState([]);
  const [loading, setLoading] = useState(false);
  const [catalogMode, setCatalogMode] = useState("all"); // "all" | "available" | "drafts"
  const [filters, setFilters] = useState(INITIAL_FILTERS);
  const [appliedFilters, setAppliedFilters] = useState(INITIAL_FILTERS);
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(6);
  const [totalPages, setTotalPages] = useState(1);
  const [totalCount, setTotalCount] = useState(0);

  // Add Movie form
  const [showAdd, setShowAdd] = useState(false);
  const [addMovieForm, setAddMovieForm] = useState(() => createInitialAddMovieForm());
  const [addMovieErrors, setAddMovieErrors] = useState({});
  const [addingMovie, setAddingMovie] = useState(false);

  // Movie Card & Edit Movie
  const [activeMovieId, setActiveMovieId] = useState(() => getMovieIdFromHash());
  const [selectedMovie, setSelectedMovie] = useState(null);
  const [movieLoading, setMovieLoading] = useState(false);
  const [movieNotFound, setMovieNotFound] = useState(false);
  const [movieNotFoundText, setMovieNotFoundText] = useState("Movie not found");
  const [isEditingMovie, setIsEditingMovie] = useState(false);
  const [editMovieForm, setEditMovieForm] = useState(() => buildEditMovieForm(null));
  const [editMovieErrors, setEditMovieErrors] = useState({});
  const [savingMovie, setSavingMovie] = useState(false);
  const [commentText, setCommentText] = useState("");

  // Schedule & Movie Sessions
  const [showSchedule, setShowSchedule] = useState(() => window.location.hash === "#schedule");
  const [sessions, setSessions] = useState([]);
  const [sessionsLoading, setSessionsLoading] = useState(false);
  const [sessionFilters, setSessionFilters] = useState(INITIAL_SESSION_FILTERS);
  const [appliedSessionFilters, setAppliedSessionFilters] = useState(INITIAL_SESSION_FILTERS);
  const [showSessionForm, setShowSessionForm] = useState(false);
  const [editingSessionId, setEditingSessionId] = useState(null);
  const [sessionForm, setSessionForm] = useState(() => createInitialSessionForm());
  const [sessionSaving, setSessionSaving] = useState(false);
  const [deletingSessionId, setDeletingSessionId] = useState(null);

  // Sessions on Movie Details Page
  const [movieSessions, setMovieSessions] = useState([]);
  const [movieSessionsLoading, setMovieSessionsLoading] = useState(false);
  const [movieSessionsError, setMovieSessionsError] = useState("");

  // Subscriptions & Stripe
  const [plans, setPlans] = useState([]);
  const [mySub, setMySub] = useState(null);
  const [subLoading, setSubLoading] = useState(false);
  const [checkoutPlanId, setCheckoutPlanId] = useState(null);

  // Views
  const [showProfile, setShowProfile] = useState(false);
  const [showSubscriptions, setShowSubscriptions] = useState(false);
  const [showSuggestions, setShowSuggestions] = useState(false);
  const [showAdmin, setShowAdmin] = useState(false);
  const [profileData, setProfileData] = useState(null);
  const [profileForm, setProfileForm] = useState({
    displayName: "",
    city: "",
    favoriteGenre: "",
    phoneNumber: "",
  });
  const [profileSaving, setProfileSaving] = useState(false);

  const currentTier = normalizeTier(mySub?.tier || mySub?.planTier || mySub?.planName);
  const canManageCatalog = auth?.role === "Admin" || auth?.role === "Manager";
  const canDeleteMovie = auth?.role === "Admin";
  const isAdmin = auth?.role === "Admin";

  const showAlert = useCallback((type, text, scrollTop = false) => {
    setMsg({ type, text });
    if (scrollTop) {
      window.scrollTo({ top: 0, behavior: "smooth" });
    }
  }, []);

  useEffect(() => {
    const onExpired = () => {
      setAuth(null);
      setActiveMovieId(null);
      setSelectedMovie(null);
      setMovieNotFound(false);
      setIsEditingMovie(false);
      setEditMovieErrors({});
      setAddMovieErrors({});
      setShowProfile(false);
      setShowSubscriptions(false);
      setShowSchedule(false);
      setShowSuggestions(false);
      setShowAdmin(false);
      setSessions([]);
      setAllMoviesOptions([]);
      setMovieSessions([]);
      clearViewHash();
      setMsg({ type: "error", text: "Session expired. Please log in again." });
    };
    window.addEventListener("auth-expired", onExpired);
    return () => window.removeEventListener("auth-expired", onExpired);
  }, []);

  useEffect(() => {
    const onHashChange = () => {
      const movieId = getMovieIdFromHash();
      if (movieId) {
        setShowSchedule(false);
        setShowProfile(false);
        setShowSubscriptions(false);
        setShowSuggestions(false);
        setShowAdmin(false);
        setIsEditingMovie(false);
        setEditMovieErrors({});
        setMovieNotFound(false);
        setActiveMovieId(movieId);
      } else if (window.location.hash === "#schedule") {
        setActiveMovieId(null);
        setSelectedMovie(null);
        setMovieNotFound(false);
        setIsEditingMovie(false);
        setEditMovieErrors({});
        setShowProfile(false);
        setShowSubscriptions(false);
        setShowSuggestions(false);
        setShowAdmin(false);
        setShowSchedule(true);
      } else {
        setActiveMovieId(null);
        setSelectedMovie(null);
        setMovieNotFound(false);
        setIsEditingMovie(false);
        setEditMovieErrors({});
        setShowProfile(false);
        setShowSubscriptions(false);
        setShowSuggestions(false);
        setShowAdmin(false);
        setShowSchedule(false);
      }
    };
    window.addEventListener("hashchange", onHashChange);
    return () => window.removeEventListener("hashchange", onHashChange);
  }, []);

  const loadSubscriptionData = useCallback(async () => {
    if (!auth) return;
    setSubLoading(true);
    try {
      const [plansRes, subRes] = await Promise.allSettled([
        api("/Subscription/plans"),
        api("/Subscription/my"),
      ]);
      if (plansRes.status === "fulfilled" && Array.isArray(plansRes.value)) {
        setPlans(plansRes.value);
      }
      if (subRes.status === "fulfilled") {
        setMySub(subRes.value);
      }
    } finally {
      setSubLoading(false);
    }
  }, [auth]);

  const loadMovieOptions = useCallback(async () => {
    if (!auth) return;
    const requests = [api("/Movie")];
    if (canManageCatalog) {
      requests.push(api("/Movie/drafts"));
    }
    const results = await Promise.allSettled(requests);
    const map = new Map();
    for (const r of results) {
      if (r.status === "fulfilled" && Array.isArray(r.value)) {
        for (const m of r.value) {
          map.set(m.id, m);
        }
      }
    }
    setAllMoviesOptions(Array.from(map.values()).sort((a, b) => a.id - b.id));
  }, [auth, canManageCatalog]);

  const loadMovies = useCallback(async () => {
    if (!auth) return;
    setLoading(true);
    try {
      if (catalogMode === "available") {
        const res = await api("/Movie/available");
        const list = Array.isArray(res) ? res : res?.items || [];
        setMovies(list);
        setTotalCount(res?.totalCount ?? list.length);
        setTotalPages(Math.max(1, res?.totalPages ?? 1));
      } else if (catalogMode === "drafts") {
        const drafts = await api("/Movie/drafts");
        const list = Array.isArray(drafts) ? drafts : [];
        setMovies(list);
        setTotalCount(list.length);
        setTotalPages(1);
      } else {
        const params = new URLSearchParams();
        params.set("Page", String(page));
        params.set("PageSize", String(pageSize));
        if (appliedFilters.key.trim()) params.set("Key", appliedFilters.key.trim());
        if (appliedFilters.name.trim()) params.set("Name", appliedFilters.name.trim());
        if (appliedFilters.genre.trim()) params.set("Genre", appliedFilters.genre.trim());
        if (appliedFilters.year.trim()) params.set("Year", appliedFilters.year.trim());
        if (appliedFilters.country.trim()) params.set("Country", appliedFilters.country.trim());

        const paged = await api(`/Movie/search?${params.toString()}`);
        setMovies(paged.items || []);
        setTotalCount(paged.totalCount ?? 0);
        setTotalPages(Math.max(1, paged.totalPages ?? 1));
      }
    } catch (e) {
      setMsg({ type: "error", text: e.message });
    } finally {
      setLoading(false);
    }
  }, [auth, catalogMode, page, pageSize, appliedFilters]);

  const loadSessions = useCallback(async () => {
    if (!auth) return;
    setSessionsLoading(true);
    try {
      const params = new URLSearchParams();
      if (appliedSessionFilters.date) params.set("date", appliedSessionFilters.date);
      if (appliedSessionFilters.maxPrice !== "") {
        params.set("maxPrice", String(appliedSessionFilters.maxPrice));
      }
      if (appliedSessionFilters.movieId) {
        params.set("movieId", String(appliedSessionFilters.movieId));
      }

      const qs = params.toString();
      const res = await api(`/MovieSession${qs ? `?${qs}` : ""}`);
      setSessions(Array.isArray(res) ? res : []);
    } catch (err) {
      showAlert("error", err.message, true);
    } finally {
      setSessionsLoading(false);
    }
  }, [auth, appliedSessionFilters, showAlert]);

  const loadSelectedMovieSessions = useCallback(async (movieId) => {
    setMovieSessionsLoading(true);
    setMovieSessionsError("");
    try {
      const res = await api(`/Movie/${movieId}/sessions`);
      setMovieSessions(Array.isArray(res) ? res : []);
    } catch (err) {
      setMovieSessions([]);
      if (err.status !== 404) {
        setMovieSessionsError(err.message);
      }
    } finally {
      setMovieSessionsLoading(false);
    }
  }, []);

  useEffect(() => {
    loadSubscriptionData();
  }, [loadSubscriptionData]);

  useEffect(() => {
    loadMovieOptions();
  }, [loadMovieOptions]);

  useEffect(() => {
    loadMovies();
  }, [loadMovies]);

  useEffect(() => {
    if (auth && showSchedule) {
      loadSessions();
    }
  }, [auth, showSchedule, loadSessions]);

  useEffect(() => {
    if (!auth || !activeMovieId) return;

    let cancelled = false;
    setMovieLoading(true);
    setMovieNotFound(false);
    setMovieSessionsLoading(true);
    setMovieSessionsError("");

    Promise.allSettled([
      api(`/Movie/${activeMovieId}`),
      api(`/Movie/${activeMovieId}/sessions`),
    ]).then(([movieRes, sessionsRes]) => {
      if (cancelled) return;

      if (movieRes.status === "fulfilled") {
        setSelectedMovie(movieRes.value);
        setMovieNotFound(false);
      } else {
        setSelectedMovie(null);
        if (movieRes.reason?.status === 404) {
          setMovieNotFound(true);
          setMovieNotFoundText("Movie not found");
        } else {
          showAlert(
            "error",
            movieRes.reason?.message || "Failed to load movie.",
            true
          );
        }
      }

      if (sessionsRes.status === "fulfilled") {
        setMovieSessions(Array.isArray(sessionsRes.value) ? sessionsRes.value : []);
      } else {
        setMovieSessions([]);
        if (sessionsRes.reason?.status !== 404) {
          setMovieSessionsError(sessionsRes.reason?.message || "");
        }
      }

      setMovieLoading(false);
      setMovieSessionsLoading(false);
    });

    return () => {
      cancelled = true;
    };
  }, [auth, activeMovieId, showAlert]);

  // Handle return from Stripe Checkout (?session_id=... or ?canceled=true)
  useEffect(() => {
    if (!auth) return;
    const params = new URLSearchParams(window.location.search);
    const sessionId = params.get("session_id");
    const canceled = params.get("canceled");

    if (!sessionId && !canceled) return;

    window.history.replaceState({}, "", window.location.pathname);

    if (canceled) {
      setShowSchedule(false);
      setActiveMovieId(null);
      setShowSubscriptions(true);
      setMsg({ type: "error", text: "Stripe payment was canceled." });
      return;
    }

    if (sessionId) {
      (async () => {
        setSubLoading(true);
        try {
          const confirmed = await api(
            `/Subscription/confirm-session?sessionId=${encodeURIComponent(sessionId)}`,
            "POST"
          );
          setMySub(confirmed);
          setShowSchedule(false);
          setActiveMovieId(null);
          setShowSubscriptions(true);
          setMsg({
            type: "success",
            text: `Payment confirmed! Active plan: ${confirmed?.planName || normalizeTier(confirmed?.tier)}.`,
          });
          await loadMovies();
        } catch (err) {
          setMsg({ type: "error", text: `Payment verification failed: ${err.message}` });
        } finally {
          setSubLoading(false);
        }
      })();
    }
  }, [auth, loadMovies]);

  const handleAuth = async (e) => {
    e.preventDefault();
    setMsg({ type: "", text: "" });
    const formData = Object.fromEntries(new FormData(e.target));
    formData.login = loginInput.trim();
    if (isReg) formData.age = Number(formData.age);

    try {
      const res = await api(isReg ? "/User/register" : "/User/login", "POST", formData);
      if (isReg) {
        setMsg({ type: "success", text: "Registration successful! Please log in." });
        setIsReg(false);
        e.target.reset();
      } else {
        const claims = parseJwt(res.accessToken);
        const authData = {
          ...res,
          ...claims,
          email: claims.email || formData.login,
        };
        localStorage.setItem("auth", JSON.stringify(authData));
        setAuth(authData);
        setMsg({ type: "success", text: `Logged in as ${authData.email}` });
      }
    } catch (err) {
      setMsg({ type: "error", text: err.message });
    }
  };

  const handleSelectPlan = async (plan) => {
    setMsg({ type: "", text: "" });
    setCheckoutPlanId(plan.id);
    const planTier = normalizeTier(plan.tier);

    try {
      if (planTier === "Free" || Number(plan.price) <= 0) {
        const sub = await api("/Subscription/subscribe", "POST", { planId: plan.id });
        setMySub(sub);
        setMsg({ type: "success", text: `Switched to ${plan.name} plan.` });
        await loadMovies();
      } else {
        const res = await api("/Subscription/checkout", "POST", { planId: plan.id });
        if (res?.checkoutUrl) {
          window.location.href = res.checkoutUrl;
        } else {
          throw new Error("Stripe checkout URL was not returned.");
        }
      }
    } catch (err) {
      setMsg({ type: "error", text: err.message });
    } finally {
      setCheckoutPlanId(null);
    }
  };

  const handleSearchSubmit = (e) => {
    e.preventDefault();
    setMsg({ type: "", text: "" });
    setPage(1);
    setAppliedFilters({ ...filters });
  };

  const handleResetFilters = () => {
    setMsg({ type: "", text: "" });
    setFilters(INITIAL_FILTERS);
    setAppliedFilters(INITIAL_FILTERS);
    setPage(1);
  };

  const handleBackToMovies = () => {
    setMsg({ type: "", text: "" });
    setActiveMovieId(null);
    setSelectedMovie(null);
    setMovieNotFound(false);
    setIsEditingMovie(false);
    setEditMovieErrors({});
    setShowProfile(false);
    setShowSubscriptions(false);
    setShowSchedule(false);
    setShowSuggestions(false);
    setShowAdmin(false);
    clearViewHash();
  };

  const handleOpenSchedule = () => {
    setMsg({ type: "", text: "" });
    setActiveMovieId(null);
    setSelectedMovie(null);
    setMovieNotFound(false);
    setIsEditingMovie(false);
    setEditMovieErrors({});
    setShowProfile(false);
    setShowSubscriptions(false);
    setShowSuggestions(false);
    setShowAdmin(false);
    setShowSchedule(true);
    window.history.pushState(null, "", "#schedule");
    loadMovieOptions();
  };

  const handleSessionFilterSubmit = (e) => {
    e.preventDefault();
    setMsg({ type: "", text: "" });
    setAppliedSessionFilters({ ...sessionFilters });
  };

  const handleResetSessionFilters = () => {
    setMsg({ type: "", text: "" });
    setSessionFilters(INITIAL_SESSION_FILTERS);
    setAppliedSessionFilters(INITIAL_SESSION_FILTERS);
  };

  const handleOpenAddSession = (presetMovieId = "") => {
    setMsg({ type: "", text: "" });
    setActiveMovieId(null);
    setSelectedMovie(null);
    setMovieNotFound(false);
    setIsEditingMovie(false);
    setEditMovieErrors({});
    setShowProfile(false);
    setShowSubscriptions(false);
    setShowSuggestions(false);
    setShowAdmin(false);
    setShowSchedule(true);
    window.history.replaceState(null, "", "#schedule");

    const fallbackMovieId = presetMovieId || allMoviesOptions[0]?.id || "";
    setEditingSessionId(null);
    setSessionForm(createInitialSessionForm(fallbackMovieId));
    setShowSessionForm(true);
    loadMovieOptions();
    window.scrollTo({ top: 0, behavior: "smooth" });
  };

  const handleStartEditSession = (session) => {
    setMsg({ type: "", text: "" });
    setActiveMovieId(null);
    setSelectedMovie(null);
    setMovieNotFound(false);
    setIsEditingMovie(false);
    setEditMovieErrors({});
    setShowProfile(false);
    setShowSubscriptions(false);
    setShowSuggestions(false);
    setShowAdmin(false);
    setShowSchedule(true);
    window.history.replaceState(null, "", "#schedule");

    setEditingSessionId(session.id);
    setSessionForm({
      movieId: String(session.movieId),
      startsAt: toDateTimeLocal(session.startsAt),
      hallName: session.hallName || "",
      price: String(session.price),
      availableSeats: String(session.availableSeats),
    });
    setShowSessionForm(true);
    loadMovieOptions();
    window.scrollTo({ top: 0, behavior: "smooth" });
  };

  const handleCancelSessionForm = () => {
    setEditingSessionId(null);
    setShowSessionForm(false);
    setSessionForm(createInitialSessionForm(allMoviesOptions[0]?.id || ""));
  };

  const handleSaveSession = async (e) => {
    e.preventDefault();
    setMsg({ type: "", text: "" });
    setSessionSaving(true);

    const payload = {
      movieId: Number(sessionForm.movieId || 0),
      startsAt: fromDateTimeLocal(sessionForm.startsAt),
      hallName: sessionForm.hallName,
      price: sessionForm.price === "" ? 0 : Number(sessionForm.price),
      availableSeats:
        sessionForm.availableSeats === "" ? 0 : Number(sessionForm.availableSeats),
    };

    try {
      if (editingSessionId) {
        const updated = await api(
          `/MovieSession/${editingSessionId}`,
          "PUT",
          payload
        );
        showAlert(
          "success",
          `Session #${updated.id} for "${updated.movieTitle}" updated!`,
          true
        );
      } else {
        const created = await api("/MovieSession", "POST", payload);
        showAlert(
          "success",
          `Session #${created.id} for "${created.movieTitle}" created!`,
          true
        );
      }

      setEditingSessionId(null);
      setShowSessionForm(false);
      setSessionForm(createInitialSessionForm(allMoviesOptions[0]?.id || ""));
      await loadSessions();
    } catch (err) {
      showAlert("error", err.message, true);
    } finally {
      setSessionSaving(false);
    }
  };

  const handleDeleteSession = async (session) => {
    setMsg({ type: "", text: "" });
    setDeletingSessionId(session.id);

    try {
      await api(`/MovieSession/${session.id}`, "DELETE");
      if (editingSessionId === session.id) {
        handleCancelSessionForm();
      }
      showAlert("success", `Session #${session.id} deleted.`, true);

      const tasks = [];
      if (showSchedule) tasks.push(loadSessions());
      if (activeMovieId === session.movieId) {
        tasks.push(loadSelectedMovieSessions(session.movieId));
      }
      await Promise.all(tasks);
    } catch (err) {
      showAlert("error", err.message, true);
    } finally {
      setDeletingSessionId(null);
    }
  };

  const handleAddMovie = async (e) => {
    e.preventDefault();
    setMsg({ type: "", text: "" });
    setAddMovieErrors({});
    setAddingMovie(true);

    const payload = {
      title: addMovieForm.title,
      genre: addMovieForm.genre,
      releaseYear: toNumberOrZero(addMovieForm.releaseYear),
      durationMinutes: toNumberOrZero(addMovieForm.durationMinutes),
      rating: toNumberOrZero(addMovieForm.rating),
      country: addMovieForm.country,
      requiredTier: addMovieForm.requiredTier,
      posterUrl: addMovieForm.posterUrl,
      filmUrl: addMovieForm.filmUrl,
      shortDescription: addMovieForm.shortDescription,
      description: addMovieForm.description,
    };

    try {
      const created = await api("/Movie", "POST", payload);
      if (addMovieForm.publishNow && created?.id) {
        await api(`/Movie/${created.id}/publish`, "POST");
        showAlert(
          "success",
          `Film "${created.title}" created and published!`,
          true
        );
      } else {
        showAlert("success", `Film "${created.title}" saved to Drafts.`, true);
      }
      setShowAdd(false);
      setAddMovieForm(createInitialAddMovieForm());
      setAddMovieErrors({});
      await Promise.all([loadMovies(), loadMovieOptions()]);
    } catch (err) {
      setAddMovieErrors(err.fieldErrors || {});
      showAlert("error", err.message, true);
    } finally {
      setAddingMovie(false);
    }
  };

  const handleStartEditMovie = () => {
    if (!selectedMovie) return;
    setMsg({ type: "", text: "" });
    setEditMovieErrors({});
    setEditMovieForm(buildEditMovieForm(selectedMovie));
    setIsEditingMovie(true);
  };

  const handleCancelEditMovie = () => {
    setEditMovieErrors({});
    setIsEditingMovie(false);
  };

  const handleSaveEditMovie = async (e) => {
    e.preventDefault();
    if (!selectedMovie) return;
    setMsg({ type: "", text: "" });
    setEditMovieErrors({});
    setSavingMovie(true);

    const payload = {
      title: editMovieForm.title,
      durationMinutes: toNumberOrZero(editMovieForm.durationMinutes),
      shortDescription: editMovieForm.shortDescription,
      description: editMovieForm.description,
      genre: editMovieForm.genre,
      releaseYear: toNumberOrZero(editMovieForm.releaseYear),
      rating: toNumberOrZero(editMovieForm.rating),
      country: editMovieForm.country,
      posterUrl: editMovieForm.posterUrl,
      filmUrl: editMovieForm.filmUrl,
    };

    try {
      const updated = await api(`/Movie/${selectedMovie.id}`, "PUT", payload);
      let freshMovie = {
        ...updated,
        comments:
          Array.isArray(updated?.comments) && updated.comments.length > 0
            ? updated.comments
            : selectedMovie.comments || [],
      };
      try {
        freshMovie = await api(`/Movie/${selectedMovie.id}`);
      } catch {
        // Keep data returned by PUT if follow-up GET fails
      }

      setSelectedMovie(freshMovie);
      setIsEditingMovie(false);
      setEditMovieErrors({});
      showAlert("success", `Movie "${freshMovie.title}" updated successfully!`, true);
      await Promise.all([loadMovies(), loadMovieOptions()]);
    } catch (err) {
      if (err.status === 404) {
        setSelectedMovie(null);
        setIsEditingMovie(false);
        setMovieNotFound(true);
        setMovieNotFoundText("Movie not found");
        showAlert("error", "Movie not found", true);
      } else {
        setEditMovieErrors(err.fieldErrors || {});
        showAlert("error", err.message, true);
      }
    } finally {
      setSavingMovie(false);
    }
  };

  const handleTogglePublish = async (movie) => {
    setMsg({ type: "", text: "" });
    const action = movie.isPublished ? "unpublish" : "publish";
    try {
      await api(`/Movie/${movie.id}/${action}`, "POST");
      const nextPublished = !movie.isPublished;
      showAlert(
        "success",
        `Film "${movie.title}" ${nextPublished ? "published" : "moved to drafts"}!`,
        true
      );
      if (selectedMovie?.id === movie.id) {
        setSelectedMovie((prev) => ({ ...prev, isPublished: nextPublished }));
      }
      await Promise.all([loadMovies(), loadMovieOptions()]);
    } catch (err) {
      showAlert("error", err.message, true);
    }
  };

  const handleRemove = async (id) => {
    setMsg({ type: "", text: "" });
    try {
      await api(`/Movie/${id}`, "DELETE");
      if (activeMovieId === id) {
        setActiveMovieId(null);
        setSelectedMovie(null);
        setIsEditingMovie(false);
        setMovieSessions([]);
        clearViewHash();
      }
      showAlert("success", `Film #${id} deleted successfully.`, true);
      await Promise.all([loadMovies(), loadMovieOptions()]);
    } catch (err) {
      showAlert("error", err.message, true);
    }
  };

  const handleOpenMovie = (movieOrId) => {
    setMsg({ type: "", text: "" });
    setCommentText("");
    setShowProfile(false);
    setShowSubscriptions(false);
    setShowSchedule(false);
    setShowSuggestions(false);
    setShowAdmin(false);
    setIsEditingMovie(false);
    setEditMovieErrors({});
    setMovieNotFound(false);

    const movieId = typeof movieOrId === "object" ? movieOrId.id : Number(movieOrId);
    const cached =
      typeof movieOrId === "object"
        ? movieOrId
        : movies.find((m) => m.id === movieId) ||
          allMoviesOptions.find((m) => m.id === movieId) ||
          null;

    setSelectedMovie(cached);
    setActiveMovieId(movieId);
    if (window.location.hash !== `#movie/${movieId}`) {
      window.history.pushState(null, "", `#movie/${movieId}`);
    }
    window.scrollTo({ top: 0, behavior: "smooth" });
  };

  const handleWatchMovie = async (movie) => {
    setMsg({ type: "", text: "" });
    try {
      const watchData = await api(`/Movie/${movie.id}/watch`);
      const url = watchData?.filmUrl || movie.filmUrl;
      if (!url) {
        throw new Error("Video stream URL is unavailable.");
      }
      window.open(url, "_blank", "noopener,noreferrer");
    } catch (err) {
      showAlert("error", err.message, true);
    }
  };

  const handleAddComment = async (e) => {
    e.preventDefault();
    if (!selectedMovie) return;
    setMsg({ type: "", text: "" });
    const text = commentText.trim();
    if (!text) return;

    try {
      const created = await api("/MovieComment", "POST", {
        movieId: selectedMovie.id,
        authorName: auth?.email || auth?.uniqueName || "User",
        text,
      });

      const updatedComments = [...(selectedMovie.comments || []), created];
      setSelectedMovie((prev) => ({ ...prev, comments: updatedComments }));
      setMovies((prev) =>
        prev.map((m) => (m.id === selectedMovie.id ? { ...m, comments: updatedComments } : m))
      );
      setCommentText("");
    } catch (err) {
      showAlert("error", err.message, true);
    }
  };

  const handleDeleteComment = async (commentId) => {
    if (!selectedMovie) return;
    try {
      await api(`/MovieComment/${commentId}`, "DELETE");
      const updatedComments = (selectedMovie.comments || []).filter((c) => c.id !== commentId);
      setSelectedMovie((prev) => ({ ...prev, comments: updatedComments }));
      setMovies((prev) =>
        prev.map((m) => (m.id === selectedMovie.id ? { ...m, comments: updatedComments } : m))
      );
    } catch (err) {
      showAlert("error", err.message, true);
    }
  };

  const handleOpenProfile = async () => {
    setMsg({ type: "", text: "" });
    setActiveMovieId(null);
    setSelectedMovie(null);
    setMovieNotFound(false);
    setIsEditingMovie(false);
    setEditMovieErrors({});
    setShowSubscriptions(false);
    setShowSchedule(false);
    setShowSuggestions(false);
    setShowAdmin(false);
    clearViewHash();
    setShowProfile(true);
    try {
      const info = await api("/Profile/GetUser");
      setProfileData(info);
      setProfileForm({
        displayName: info?.displayName || "",
        city: info?.city || "",
        favoriteGenre: info?.favoriteGenre || "",
        phoneNumber: info?.phoneNumber || "",
      });
    } catch (err) {
      setMsg({ type: "error", text: err.message });
    }
  };

  const handleUpdateProfile = async (e) => {
    e.preventDefault();
    setMsg({ type: "", text: "" });
    setProfileSaving(true);
    try {
      const updated = await api("/Profile/UpdateProfile", "PUT", profileForm);
      setProfileData(updated);
      setProfileForm({
        displayName: updated?.displayName || "",
        city: updated?.city || "",
        favoriteGenre: updated?.favoriteGenre || "",
        phoneNumber: updated?.phoneNumber || "",
      });
      setMsg({ type: "success", text: "Profile updated successfully!" });
    } catch (err) {
      setMsg({ type: "error", text: err.message });
    } finally {
      setProfileSaving(false);
    }
  };

  const handleOpenSubscriptions = () => {
    setMsg({ type: "", text: "" });
    setActiveMovieId(null);
    setSelectedMovie(null);
    setMovieNotFound(false);
    setIsEditingMovie(false);
    setEditMovieErrors({});
    setShowProfile(false);
    setShowSchedule(false);
    setShowSuggestions(false);
    setShowAdmin(false);
    clearViewHash();
    setShowSubscriptions(true);
    loadSubscriptionData();
  };

  const handleOpenSuggestions = () => {
    setMsg({ type: "", text: "" });
    setActiveMovieId(null);
    setSelectedMovie(null);
    setMovieNotFound(false);
    setIsEditingMovie(false);
    setEditMovieErrors({});
    setShowProfile(false);
    setShowSchedule(false);
    setShowSubscriptions(false);
    setShowAdmin(false);
    clearViewHash();
    setShowSuggestions(true);
  };

  const handleOpenAdmin = () => {
    setMsg({ type: "", text: "" });
    setActiveMovieId(null);
    setSelectedMovie(null);
    setMovieNotFound(false);
    setIsEditingMovie(false);
    setEditMovieErrors({});
    setShowProfile(false);
    setShowSchedule(false);
    setShowSubscriptions(false);
    setShowSuggestions(false);
    clearViewHash();
    setShowAdmin(true);
  };

  const handleChangePassword = async (e) => {
    e.preventDefault();
    setMsg({ type: "", text: "" });
    const data = Object.fromEntries(new FormData(e.target));
    try {
      await api("/Profile/ChangePassword", "PUT", data);
      setMsg({ type: "success", text: "Password changed successfully!" });
      e.target.reset();
    } catch (err) {
      setMsg({ type: "error", text: err.message });
    }
  };

  const handleLogout = async () => {
    try {
      if (auth?.refreshToken) {
        await api("/User/logout", "POST", { refreshToken: auth.refreshToken }, false);
      }
    } catch {
      // ignore network error on logout
    } finally {
      localStorage.removeItem("auth");
      setAuth(null);
      setActiveMovieId(null);
      setSelectedMovie(null);
      setMovieNotFound(false);
      setIsEditingMovie(false);
      setEditMovieErrors({});
      setAddMovieErrors({});
      setShowProfile(false);
      setShowSubscriptions(false);
      setShowSchedule(false);
      setShowSuggestions(false);
      setShowAdmin(false);
      setShowSessionForm(false);
      setEditingSessionId(null);
      setSessions([]);
      setAllMoviesOptions([]);
      setMovieSessions([]);
      setMySub(null);
      clearViewHash();
      setMsg({ type: "", text: "" });
    }
  };

  const canWatchMovie = (movie) => {
    if (canManageCatalog) return true;
    if (typeof movie?.hasAccess === "boolean") return movie.hasAccess;
    const movieTier = normalizeTier(movie?.requiredTier);
    return (TIER_ORDER[currentTier] ?? 0) >= (TIER_ORDER[movieTier] ?? 0);
  };

  if (!auth) {
    return (
      <div className="auth-screen">
        <div className="auth-box">
          <h2 className="auth-title">{isReg ? "REGISTER" : "CINEMA LOGIN"}</h2>
          {msg.text && <div className={`alert ${msg.type}`}>{msg.text}</div>}

          <form onSubmit={handleAuth} className="auth-form">
            <input
              name="login"
              placeholder="Email or Login"
              value={loginInput}
              onChange={(e) => setLoginInput(e.target.value)}
              required
            />
            <input name="pass" type="password" placeholder="Password" required />
            {isReg && (
              <>
                <input name="confirmPassword" type="password" placeholder="Confirm Password" required />
                <input name="name" placeholder="Name" required />
                <input name="surname" placeholder="Surname" required />
                <input name="age" type="number" defaultValue={18} placeholder="Age" required />
              </>
            )}
            <div className="auth-buttons">
              <button type="submit" className="btn-primary">
                {isReg ? "Register" : "Login"}
              </button>
              <button
                type="button"
                className="btn-secondary"
                onClick={() => {
                  setMsg({ type: "", text: "" });
                  setIsReg(!isReg);
                }}
              >
                {isReg ? "Login" : "Register"}
              </button>
            </div>
          </form>
        </div>
      </div>
    );
  }

  return (
    <div className="movies-screen">
      <div className="movies-container">
        <div className="top-bar">
          <div className="nav-actions">
            {activeMovieId || showProfile || showSubscriptions || showSchedule || showSuggestions || showAdmin ? (
              <button className="btn-add-film" onClick={handleBackToMovies}>
                ← Back to Movies
              </button>
            ) : (
              canManageCatalog && (
                <button
                  className="btn-add-film"
                  onClick={() => {
                    setAddMovieErrors({});
                    setShowAdd(!showAdd);
                  }}
                >
                  {showAdd ? "Close Form" : "+ Add Film"}
                </button>
              )
            )}

            {showSchedule && canManageCatalog && (
              <button
                type="button"
                className="btn-add-film"
                onClick={() => {
                  if (showSessionForm && !editingSessionId) {
                    handleCancelSessionForm();
                  } else {
                    handleOpenAddSession();
                  }
                }}
              >
                {showSessionForm && !editingSessionId ? "Close Session Form" : "+ Add Session"}
              </button>
            )}

            {!showSchedule && (
              <button type="button" className="btn-secondary" onClick={handleOpenSchedule}>
                Schedule (Sessions)
              </button>
            )}

            {!showSuggestions && (
              <button type="button" className="btn-secondary" onClick={handleOpenSuggestions}>
                Club Suggestions
              </button>
            )}

            {!showSubscriptions && (
              <button className="btn-secondary" onClick={handleOpenSubscriptions}>
                ★ Plans ({currentTier})
              </button>
            )}

            {!showProfile && (
              <button className="btn-secondary" onClick={handleOpenProfile}>
                My Profile
              </button>
            )}

            {isAdmin && !showAdmin && (
              <button type="button" className="btn-secondary" onClick={handleOpenAdmin}>
                Admin Panel
              </button>
            )}
          </div>

          <div className="user-bar">
            <span className="user-email-badge">
              <b>{auth.email || auth.uniqueName}</b>
              <span className="role-pill">{auth.role}</span>
              <span className={`tier-pill tier-${currentTier.toLowerCase()}`}>
                {currentTier}
                {mySub?.daysRemaining > 0 ? ` • ${mySub.daysRemaining}d` : ""}
              </span>
            </span>
            <button className="btn-logout" onClick={handleLogout}>
              Logout
            </button>
          </div>
        </div>

        {msg.text && <div className={`alert ${msg.type}`}>{msg.text}</div>}

        {showSchedule ? (
          <div className="schedule-section">
            <div className="schedule-header">
              <h2 className="auth-title schedule-title">CINEMA SCHEDULE</h2>
              <div className="schedule-meta-badges">
                <span className="meta-pill">Timezone: Europe/Kyiv</span>
                <span className="meta-pill">Sorted: Nearest First</span>
              </div>
            </div>

            {canManageCatalog && showSessionForm && (
              <form
                onSubmit={handleSaveSession}
                className="add-film-form session-form"
                noValidate
              >
                <h3 className="session-form-title">
                  {editingSessionId ? `Edit Session #${editingSessionId}` : "Create New Session"}
                </h3>
                <div className="form-grid">
                  <label className="sketch-field">
                    <span>Film (from API)</span>
                    <select
                      className="tier-select"
                      value={sessionForm.movieId}
                      onChange={(e) =>
                        setSessionForm({ ...sessionForm, movieId: e.target.value })
                      }
                    >
                      <option value="">-- Select film --</option>
                      {allMoviesOptions.map((m) => (
                        <option key={m.id} value={m.id}>
                          #{m.id} — {m.title}
                          {!m.isPublished ? " (Draft)" : ""}
                        </option>
                      ))}
                    </select>
                  </label>

                  <label className="sketch-field">
                    <span>Start Date & Time (Europe/Kyiv)</span>
                    <input
                      type="datetime-local"
                      value={sessionForm.startsAt}
                      onChange={(e) =>
                        setSessionForm({ ...sessionForm, startsAt: e.target.value })
                      }
                    />
                  </label>

                  <label className="sketch-field">
                    <span>Hall Name</span>
                    <input
                      type="text"
                      placeholder="e.g. Hall A"
                      value={sessionForm.hallName}
                      onChange={(e) =>
                        setSessionForm({ ...sessionForm, hallName: e.target.value })
                      }
                    />
                  </label>

                  <label className="sketch-field">
                    <span>Price (₴)</span>
                    <input
                      type="number"
                      step="0.01"
                      placeholder="e.g. 180"
                      value={sessionForm.price}
                      onChange={(e) =>
                        setSessionForm({ ...sessionForm, price: e.target.value })
                      }
                    />
                  </label>

                  <label className="sketch-field span-two">
                    <span>Available Seats</span>
                    <input
                      type="number"
                      step="1"
                      placeholder="e.g. 50"
                      value={sessionForm.availableSeats}
                      onChange={(e) =>
                        setSessionForm({
                          ...sessionForm,
                          availableSeats: e.target.value,
                        })
                      }
                    />
                  </label>
                </div>

                <div className="add-film-footer">
                  <span className="session-hint">
                    Dates are saved in Europe/Kyiv local server time (no UTC conversion).
                  </span>
                  <div className="search-bar-actions">
                    <button
                      type="submit"
                      className="btn-primary"
                      disabled={sessionSaving}
                    >
                      {sessionSaving
                        ? "Saving..."
                        : editingSessionId
                        ? "Update Session"
                        : "Save Session"}
                    </button>
                    <button
                      type="button"
                      className="btn-secondary"
                      disabled={sessionSaving}
                      onClick={handleCancelSessionForm}
                    >
                      Cancel
                    </button>
                  </div>
                </div>
              </form>
            )}

            <form
              onSubmit={handleSessionFilterSubmit}
              className="session-filter-form"
              noValidate
            >
              <label className="sketch-field">
                <span>Date</span>
                <input
                  type="date"
                  value={sessionFilters.date}
                  onChange={(e) =>
                    setSessionFilters({ ...sessionFilters, date: e.target.value })
                  }
                />
              </label>

              <label className="sketch-field">
                <span>Max Price (₴)</span>
                <input
                  type="number"
                  step="1"
                  placeholder="e.g. 250"
                  value={sessionFilters.maxPrice}
                  onChange={(e) =>
                    setSessionFilters({ ...sessionFilters, maxPrice: e.target.value })
                  }
                />
              </label>

              <label className="sketch-field">
                <span>Film</span>
                <select
                  className="tier-select"
                  value={sessionFilters.movieId}
                  onChange={(e) =>
                    setSessionFilters({ ...sessionFilters, movieId: e.target.value })
                  }
                >
                  <option value="">All Films</option>
                  {allMoviesOptions.map((m) => (
                    <option key={m.id} value={m.id}>
                      {m.title}
                    </option>
                  ))}
                </select>
              </label>

              <div className="search-bar-actions session-filter-actions">
                <button type="submit" className="btn-primary" disabled={sessionsLoading}>
                  Filter
                </button>
                <button
                  type="button"
                  className="btn-secondary"
                  disabled={sessionsLoading}
                  onClick={handleResetSessionFilters}
                >
                  Reset
                </button>
              </div>
            </form>

            {sessionsLoading ? (
              <p className="empty-text">Loading upcoming sessions...</p>
            ) : sessions.length === 0 ? (
              <p className="empty-text">No upcoming sessions found for the selected filters.</p>
            ) : (
              <div className="sessions-table-wrap">
                <table className="sessions-table">
                  <thead>
                    <tr>
                      <th>Film</th>
                      <th>Date</th>
                      <th>Time (Kyiv)</th>
                      <th>Hall</th>
                      <th>Price</th>
                      <th>Seats</th>
                      {canManageCatalog && <th>Actions</th>}
                    </tr>
                  </thead>
                  <tbody>
                    {sessions.map((s) => {
                      const { date, time } = formatSessionDateTime(s.startsAt);
                      return (
                        <tr key={s.id}>
                          <td>
                            <button
                              type="button"
                              className="session-movie-link"
                              onClick={() => handleOpenMovie(s.movieId)}
                            >
                              {s.movieTitle}
                            </button>
                          </td>
                          <td>{date}</td>
                          <td>{time}</td>
                          <td>{s.hallName}</td>
                          <td>{Number(s.price).toFixed(2)} ₴</td>
                          <td>{s.availableSeats}</td>
                          {canManageCatalog && (
                            <td>
                              <div className="session-row-actions">
                                <button
                                  type="button"
                                  className="btn-secondary btn-session-sm"
                                  onClick={() => handleStartEditSession(s)}
                                >
                                  Edit
                                </button>
                                <button
                                  type="button"
                                  className="btn-remove btn-session-sm"
                                  disabled={deletingSessionId === s.id}
                                  onClick={() => handleDeleteSession(s)}
                                >
                                  {deletingSessionId === s.id ? "..." : "Delete"}
                                </button>
                              </div>
                            </td>
                          )}
                        </tr>
                      );
                    })}
                  </tbody>
                </table>
              </div>
            )}
          </div>
        ) : showAdmin && isAdmin ? (
          <AdminPanel
            api={api}
            currentUserId={auth.id}
            showAlert={showAlert}
          />
        ) : showSuggestions ? (
          <MovieSuggestions
            api={api}
            canManageCatalog={canManageCatalog}
            showAlert={showAlert}
          />
        ) : showSubscriptions ? (
          <div className="subscriptions-section">
            <h2 className="auth-title">SUBSCRIPTION PLANS</h2>

            <div className="current-sub-banner">
              <div>
                <b>Current Plan:</b> {mySub?.planName || currentTier}
                {mySub?.daysRemaining > 0 && (
                  <span> ({mySub.daysRemaining} days remaining)</span>
                )}
              </div>
              {mySub?.endDateUtc && currentTier !== "Free" && (
                <div className="sub-expiry">
                  Valid until: {new Date(mySub.endDateUtc).toLocaleDateString()}
                </div>
              )}
            </div>

            {subLoading && plans.length === 0 ? (
              <p className="empty-text">Loading subscription plans...</p>
            ) : (
              <div className="plans-grid">
                {plans.map((plan) => {
                  const pTier = normalizeTier(plan.tier);
                  const currentRank = TIER_ORDER[currentTier] ?? 0;
                  const planRank = TIER_ORDER[pTier] ?? 0;
                  const isCurrent = pTier === currentTier;
                  const isDowngrade = planRank < currentRank && (mySub?.daysRemaining ?? 0) > 0;
                  const isProcessing = checkoutPlanId === plan.id;

                  let buttonLabel = `Choose ${plan.name}`;
                  let disabled = isProcessing;

                  if (isProcessing) {
                    buttonLabel = "Redirecting to Stripe...";
                  } else if (isCurrent && pTier === "Free") {
                    buttonLabel = "Current Plan ✓";
                    disabled = true;
                  } else if (isCurrent && pTier !== "Free") {
                    buttonLabel = `Extend (+${plan.durationDays}d) • ${plan.price} ₴`;
                  } else if (isDowngrade) {
                    buttonLabel = "Downgrade Locked";
                    disabled = true;
                  } else if (pTier !== "Free") {
                    buttonLabel = `Upgrade via Stripe • ${plan.price} ₴`;
                  }

                  return (
                    <div
                      key={plan.id}
                      className={`plan-card ${isCurrent ? "active-plan" : ""} plan-${pTier.toLowerCase()}`}
                    >
                      <div className="plan-header">
                        <h3>{plan.name}</h3>
                        <span className={`tier-pill tier-${pTier.toLowerCase()}`}>{pTier}</span>
                      </div>

                      <div className="plan-price">
                        {Number(plan.price) === 0 ? (
                          <b>Free</b>
                        ) : (
                          <>
                            <b>{plan.price} ₴</b> <span>/ {plan.durationDays} days</span>
                          </>
                        )}
                      </div>

                      <p className="plan-desc">{plan.description}</p>

                      <ul className="plan-perks">
                        <li>✓ Free catalog movies</li>
                        <li>{planRank >= 1 ? "✓ Standard releases" : "✕ Standard releases"}</li>
                        <li>{planRank >= 2 ? "✓ Premium exclusives" : "✕ Premium exclusives"}</li>
                      </ul>

                      <button
                        type="button"
                        className={isCurrent || isDowngrade ? "btn-secondary plan-btn" : "btn-primary plan-btn"}
                        disabled={disabled}
                        onClick={() => handleSelectPlan(plan)}
                      >
                        {buttonLabel}
                      </button>
                    </div>
                  );
                })}
              </div>
            )}
          </div>
        ) : showProfile ? (
          <div className="profile-section">
            <h2 className="auth-title">USER PROFILE</h2>
            <div className="profile-info-card">
              <p><b>Email:</b> {profileData?.email || auth.email || "—"}</p>
              <p><b>Login:</b> {profileData?.login || auth.uniqueName || "—"}</p>
              <p><b>Display Name:</b> {profileData?.displayName || "—"}</p>
              <p><b>City:</b> {profileData?.city || "—"}</p>
              <p><b>Favorite Genre:</b> {profileData?.favoriteGenre || "—"}</p>
              <p><b>Phone:</b> {profileData?.phoneNumber || "—"}</p>
              <p>
                <b>Roles:</b>{" "}
                {Array.isArray(profileData?.roles) && profileData.roles.length > 0
                  ? profileData.roles.join(", ")
                  : auth.role}
              </p>
              <p>
                <b>Subscription:</b> {mySub?.planName || currentTier}
                {mySub?.daysRemaining > 0 ? ` (${mySub.daysRemaining} days left)` : ""}
              </p>
              <p><b>User ID:</b> {auth.id}</p>
            </div>

            <form onSubmit={handleUpdateProfile} className="add-film-form profile-pass-form" noValidate>
              <h3>Edit Profile</h3>
              <div className="auth-form">
                <input
                  type="text"
                  placeholder="Display Name (3–30 chars)"
                  value={profileForm.displayName}
                  onChange={(e) => setProfileForm((p) => ({ ...p, displayName: e.target.value }))}
                />
                <input
                  type="text"
                  placeholder="City"
                  value={profileForm.city}
                  onChange={(e) => setProfileForm((p) => ({ ...p, city: e.target.value }))}
                />
                <input
                  type="text"
                  placeholder="Favorite Genre"
                  value={profileForm.favoriteGenre}
                  onChange={(e) => setProfileForm((p) => ({ ...p, favoriteGenre: e.target.value }))}
                />
                <input
                  type="text"
                  placeholder="Phone Number (optional)"
                  value={profileForm.phoneNumber}
                  onChange={(e) => setProfileForm((p) => ({ ...p, phoneNumber: e.target.value }))}
                />
                <button type="submit" className="btn-primary" disabled={profileSaving}>
                  {profileSaving ? "Saving..." : "Save Profile"}
                </button>
              </div>
            </form>

            <form onSubmit={handleChangePassword} className="add-film-form profile-pass-form">
              <h3>Change Password</h3>
              <div className="auth-form">
                <input name="currentPassword" type="password" placeholder="Current Password" required />
                <input name="newPassword" type="password" placeholder="New Password (min 6 chars)" required />
                <input name="confirmNewPassword" type="password" placeholder="Confirm New Password" required />
                <button type="submit" className="btn-primary">Update Password</button>
              </div>
            </form>
          </div>
        ) : activeMovieId ? (
          movieNotFound ? (
            <div className="movie-not-found-box">
              <h2 className="auth-title">{movieNotFoundText || "Movie not found"}</h2>
              <p className="empty-text">
                The requested movie (#{activeMovieId}) does not exist or has been removed.
              </p>
              <button type="button" className="btn-primary" onClick={handleBackToMovies}>
                ← Back to Catalog
              </button>
            </div>
          ) : movieLoading && !selectedMovie ? (
            <p className="empty-text">Loading movie details...</p>
          ) : !selectedMovie ? (
            <div className="movie-not-found-box">
              <h2 className="auth-title">Movie not found</h2>
              <button type="button" className="btn-primary" onClick={handleBackToMovies}>
                ← Back to Catalog
              </button>
            </div>
          ) : (
            <div className="movie-details-page">
              <div className="movie-details-hero">
                <div className="details-poster-box">
                  <img
                    src={
                      selectedMovie.posterUrl ||
                      "https://placehold.co/400x600/fffcf9/b31a1a?text=No+Poster"
                    }
                    alt={selectedMovie.title}
                    referrerPolicy="no-referrer"
                    onError={(e) => {
                      e.currentTarget.onerror = null;
                      e.currentTarget.src = "https://placehold.co/400x600/fffcf9/b31a1a?text=No+Poster";
                    }}
                  />
                </div>

                <div className="details-info">
                  <h1 className="details-title">
                    {selectedMovie.title} <span>({selectedMovie.releaseYear})</span>
                  </h1>

                  <div className="details-meta-row">
                    <span className={`meta-pill tier-badge-${normalizeTier(selectedMovie.requiredTier).toLowerCase()}`}>
                      Tier: {normalizeTier(selectedMovie.requiredTier)}
                    </span>
                    {canManageCatalog && (
                      <span className="meta-pill">
                        {selectedMovie.isPublished ? "Published ✓" : "Draft (Unpublished)"}
                      </span>
                    )}
                    <span className="meta-pill">Genre: {selectedMovie.genre}</span>
                    <span className="meta-pill">
                      Duration: {selectedMovie.durationMinutes ?? 0} min
                    </span>
                    <span className="meta-pill">⭐ {selectedMovie.rating} / 10</span>
                    <span className="meta-pill">Country: {selectedMovie.country}</span>
                  </div>

                  <div className="details-description">
                    <h3>Short Description</h3>
                    <p>{selectedMovie.shortDescription || "No short description provided."}</p>
                  </div>

                  <div className="details-description">
                    <h3>Description</h3>
                    <p>{selectedMovie.description || "No description provided."}</p>
                  </div>

                  <div className="details-actions">
                    {canWatchMovie(selectedMovie) ? (
                      <button
                        type="button"
                        className="btn-primary btn-watch"
                        onClick={() => handleWatchMovie(selectedMovie)}
                      >
                        Watch Film ↗
                      </button>
                    ) : (
                      <button
                        type="button"
                        className="btn-primary btn-locked-upgrade"
                        onClick={handleOpenSubscriptions}
                      >
                        🔒 Requires {normalizeTier(selectedMovie.requiredTier)} — Upgrade Plan
                      </button>
                    )}

                    {canManageCatalog && (
                      <button
                        type="button"
                        className="btn-secondary"
                        onClick={() =>
                          isEditingMovie ? handleCancelEditMovie() : handleStartEditMovie()
                        }
                      >
                        {isEditingMovie ? "Close Edit Form" : "✎ Edit Movie"}
                      </button>
                    )}

                    {canManageCatalog && (
                      <button
                        type="button"
                        className="btn-secondary"
                        onClick={() => handleTogglePublish(selectedMovie)}
                      >
                        {selectedMovie.isPublished ? "Unpublish" : "Publish ✓"}
                      </button>
                    )}

                    {canDeleteMovie && (
                      <button
                        className="btn-remove btn-remove-inline"
                        onClick={() => handleRemove(selectedMovie.id)}
                      >
                        Delete Film ✕
                      </button>
                    )}
                  </div>
                </div>
              </div>

              {canManageCatalog && isEditingMovie && (
                <form
                  onSubmit={handleSaveEditMovie}
                  className="add-film-form edit-movie-form"
                  noValidate
                >
                  <h3 className="session-form-title">Edit Movie Card #{selectedMovie.id}</h3>
                  <div className="form-grid">
                    <label className="sketch-field">
                      <span>Movie Title *</span>
                      <input
                        type="text"
                        className={getFieldError(editMovieErrors, "title") ? "input-invalid" : ""}
                        value={editMovieForm.title}
                        onChange={(e) => {
                          setEditMovieForm({ ...editMovieForm, title: e.target.value });
                          clearFieldError(setEditMovieErrors, "title");
                        }}
                      />
                      {getFieldError(editMovieErrors, "title") && (
                        <span className="field-error">
                          {getFieldError(editMovieErrors, "title")}
                        </span>
                      )}
                    </label>

                    <label className="sketch-field">
                      <span>Duration (min) *</span>
                      <input
                        type="number"
                        step="1"
                        className={
                          getFieldError(editMovieErrors, "durationMinutes") ? "input-invalid" : ""
                        }
                        value={editMovieForm.durationMinutes}
                        onChange={(e) => {
                          setEditMovieForm({
                            ...editMovieForm,
                            durationMinutes: e.target.value,
                          });
                          clearFieldError(setEditMovieErrors, "durationMinutes");
                        }}
                      />
                      {getFieldError(editMovieErrors, "durationMinutes") && (
                        <span className="field-error">
                          {getFieldError(editMovieErrors, "durationMinutes")}
                        </span>
                      )}
                    </label>

                    <label className="sketch-field span-two">
                      <span>Short Description (max 300 chars)</span>
                      <input
                        type="text"
                        className={
                          getFieldError(editMovieErrors, "shortDescription") ? "input-invalid" : ""
                        }
                        placeholder="Brief teaser for the movie card"
                        value={editMovieForm.shortDescription}
                        onChange={(e) => {
                          setEditMovieForm({
                            ...editMovieForm,
                            shortDescription: e.target.value,
                          });
                          clearFieldError(setEditMovieErrors, "shortDescription");
                        }}
                      />
                      {getFieldError(editMovieErrors, "shortDescription") && (
                        <span className="field-error">
                          {getFieldError(editMovieErrors, "shortDescription")}
                        </span>
                      )}
                    </label>

                    <label className="sketch-field span-two">
                      <span>Full Description</span>
                      <textarea
                        rows="3"
                        className={
                          getFieldError(editMovieErrors, "description") ? "input-invalid" : ""
                        }
                        value={editMovieForm.description}
                        onChange={(e) => {
                          setEditMovieForm({
                            ...editMovieForm,
                            description: e.target.value,
                          });
                          clearFieldError(setEditMovieErrors, "description");
                        }}
                      />
                      {getFieldError(editMovieErrors, "description") && (
                        <span className="field-error">
                          {getFieldError(editMovieErrors, "description")}
                        </span>
                      )}
                    </label>

                    <label className="sketch-field">
                      <span>Genre</span>
                      <input
                        type="text"
                        className={getFieldError(editMovieErrors, "genre") ? "input-invalid" : ""}
                        value={editMovieForm.genre}
                        onChange={(e) => {
                          setEditMovieForm({ ...editMovieForm, genre: e.target.value });
                          clearFieldError(setEditMovieErrors, "genre");
                        }}
                      />
                      {getFieldError(editMovieErrors, "genre") && (
                        <span className="field-error">
                          {getFieldError(editMovieErrors, "genre")}
                        </span>
                      )}
                    </label>

                    <label className="sketch-field">
                      <span>Release Year</span>
                      <input
                        type="number"
                        className={
                          getFieldError(editMovieErrors, "releaseYear") ? "input-invalid" : ""
                        }
                        value={editMovieForm.releaseYear}
                        onChange={(e) => {
                          setEditMovieForm({
                            ...editMovieForm,
                            releaseYear: e.target.value,
                          });
                          clearFieldError(setEditMovieErrors, "releaseYear");
                        }}
                      />
                      {getFieldError(editMovieErrors, "releaseYear") && (
                        <span className="field-error">
                          {getFieldError(editMovieErrors, "releaseYear")}
                        </span>
                      )}
                    </label>

                    <label className="sketch-field">
                      <span>Rating (0–10)</span>
                      <input
                        type="number"
                        step="0.1"
                        className={getFieldError(editMovieErrors, "rating") ? "input-invalid" : ""}
                        value={editMovieForm.rating}
                        onChange={(e) => {
                          setEditMovieForm({ ...editMovieForm, rating: e.target.value });
                          clearFieldError(setEditMovieErrors, "rating");
                        }}
                      />
                      {getFieldError(editMovieErrors, "rating") && (
                        <span className="field-error">
                          {getFieldError(editMovieErrors, "rating")}
                        </span>
                      )}
                    </label>

                    <label className="sketch-field">
                      <span>Country</span>
                      <input
                        type="text"
                        className={getFieldError(editMovieErrors, "country") ? "input-invalid" : ""}
                        value={editMovieForm.country}
                        onChange={(e) => {
                          setEditMovieForm({ ...editMovieForm, country: e.target.value });
                          clearFieldError(setEditMovieErrors, "country");
                        }}
                      />
                      {getFieldError(editMovieErrors, "country") && (
                        <span className="field-error">
                          {getFieldError(editMovieErrors, "country")}
                        </span>
                      )}
                    </label>

                    <label className="sketch-field span-two">
                      <span>Poster URL</span>
                      <input
                        type="text"
                        className={
                          getFieldError(editMovieErrors, "posterUrl") ? "input-invalid" : ""
                        }
                        value={editMovieForm.posterUrl}
                        onChange={(e) => {
                          setEditMovieForm({ ...editMovieForm, posterUrl: e.target.value });
                          clearFieldError(setEditMovieErrors, "posterUrl");
                        }}
                      />
                      {getFieldError(editMovieErrors, "posterUrl") && (
                        <span className="field-error">
                          {getFieldError(editMovieErrors, "posterUrl")}
                        </span>
                      )}
                    </label>

                    <label className="sketch-field span-two">
                      <span>Film URL</span>
                      <input
                        type="text"
                        className={getFieldError(editMovieErrors, "filmUrl") ? "input-invalid" : ""}
                        value={editMovieForm.filmUrl}
                        onChange={(e) => {
                          setEditMovieForm({ ...editMovieForm, filmUrl: e.target.value });
                          clearFieldError(setEditMovieErrors, "filmUrl");
                        }}
                      />
                      {getFieldError(editMovieErrors, "filmUrl") && (
                        <span className="field-error">
                          {getFieldError(editMovieErrors, "filmUrl")}
                        </span>
                      )}
                    </label>
                  </div>

                  <div className="add-film-footer">
                    <span className="session-hint">
                      Title and duration are validated on the server. Current tier ({normalizeTier(selectedMovie.requiredTier)}) remains unchanged.
                    </span>
                    <div className="search-bar-actions">
                      <button type="submit" className="btn-primary" disabled={savingMovie}>
                        {savingMovie ? "Saving..." : "Save Changes"}
                      </button>
                      <button
                        type="button"
                        className="btn-secondary"
                        disabled={savingMovie}
                        onClick={handleCancelEditMovie}
                      >
                        Cancel
                      </button>
                    </div>
                  </div>
                </form>
              )}

              <div className="details-sessions-box">
                <div className="details-sessions-head">
                  <h2 className="comments-heading">
                    Upcoming Sessions ({movieSessions.length})
                  </h2>
                  <div className="schedule-meta-badges">
                    <span className="meta-pill">Timezone: Europe/Kyiv</span>
                    {canManageCatalog && (
                      <button
                        type="button"
                        className="btn-add-film"
                        onClick={() => handleOpenAddSession(selectedMovie.id)}
                      >
                        + Add Session for This Film
                      </button>
                    )}
                  </div>
                </div>

                {movieSessionsLoading ? (
                  <p className="no-comments">Loading upcoming sessions...</p>
                ) : movieSessionsError ? (
                  <div className="alert error">{movieSessionsError}</div>
                ) : movieSessions.length === 0 ? (
                  <p className="no-comments">No upcoming sessions scheduled for this movie yet.</p>
                ) : (
                  <div className="sessions-table-wrap">
                    <table className="sessions-table">
                      <thead>
                        <tr>
                          <th>Date</th>
                          <th>Time (Kyiv)</th>
                          <th>Hall</th>
                          <th>Price</th>
                          <th>Seats</th>
                          {canManageCatalog && <th>Actions</th>}
                        </tr>
                      </thead>
                      <tbody>
                        {movieSessions.map((s) => {
                          const { date, time } = formatSessionDateTime(s.startsAt);
                          return (
                            <tr key={s.id}>
                              <td>{date}</td>
                              <td>{time}</td>
                              <td>{s.hallName}</td>
                              <td>{Number(s.price).toFixed(2)} ₴</td>
                              <td>{s.availableSeats}</td>
                              {canManageCatalog && (
                                <td>
                                  <div className="session-row-actions">
                                    <button
                                      type="button"
                                      className="btn-secondary btn-session-sm"
                                      onClick={() => handleStartEditSession(s)}
                                    >
                                      Edit
                                    </button>
                                    <button
                                      type="button"
                                      className="btn-remove btn-session-sm"
                                      disabled={deletingSessionId === s.id}
                                      onClick={() => handleDeleteSession(s)}
                                    >
                                      {deletingSessionId === s.id ? "..." : "Delete"}
                                    </button>
                                  </div>
                                </td>
                              )}
                            </tr>
                          );
                        })}
                      </tbody>
                    </table>
                  </div>
                )}
              </div>

              <div className="details-comments-box">
                <h2 className="comments-heading">
                  Comments ({(selectedMovie.comments || []).length})
                </h2>

                <form onSubmit={handleAddComment} className="details-comment-form">
                  <textarea
                    rows="3"
                    value={commentText}
                    onChange={(e) => setCommentText(e.target.value)}
                    placeholder="Write your comment about this movie..."
                    required
                  />
                  <button type="submit" className="btn-primary">Post Comment</button>
                </form>

                <div className="details-comments-list">
                  {(selectedMovie.comments || []).length === 0 ? (
                    <p className="no-comments">No comments yet. Be the first to share your thoughts!</p>
                  ) : (
                    (selectedMovie.comments || []).map((c) => (
                      <div key={c.id} className="details-comment-item">
                        <div className="comment-header">
                          <span className="comment-author">{c.authorName}</span>
                          <div className="comment-meta">
                            <span>
                              {new Date(c.createdAt).toLocaleString("en-US", {
                                year: "numeric",
                                month: "short",
                                day: "numeric",
                                hour: "2-digit",
                                minute: "2-digit",
                              })}
                            </span>
                            <button
                              type="button"
                              className="btn-del-comment"
                              title="Delete comment"
                              onClick={() => handleDeleteComment(c.id)}
                            >
                              ✕
                            </button>
                          </div>
                        </div>
                        <p className="comment-text">{c.text}</p>
                      </div>
                    ))
                  )}
                </div>
              </div>
            </div>
          )
        ) : (
          <>
            {showAdd && canManageCatalog && (
              <form onSubmit={handleAddMovie} className="add-film-form" noValidate>
                <div className="form-grid">
                  <label className="sketch-field">
                    <span>Title *</span>
                    <input
                      className={getFieldError(addMovieErrors, "title") ? "input-invalid" : ""}
                      placeholder="Title"
                      value={addMovieForm.title}
                      onChange={(e) => {
                        setAddMovieForm({ ...addMovieForm, title: e.target.value });
                        clearFieldError(setAddMovieErrors, "title");
                      }}
                    />
                    {getFieldError(addMovieErrors, "title") && (
                      <span className="field-error">
                        {getFieldError(addMovieErrors, "title")}
                      </span>
                    )}
                  </label>

                  <label className="sketch-field">
                    <span>Genre</span>
                    <input
                      className={getFieldError(addMovieErrors, "genre") ? "input-invalid" : ""}
                      placeholder="Genre"
                      value={addMovieForm.genre}
                      onChange={(e) => {
                        setAddMovieForm({ ...addMovieForm, genre: e.target.value });
                        clearFieldError(setAddMovieErrors, "genre");
                      }}
                    />
                    {getFieldError(addMovieErrors, "genre") && (
                      <span className="field-error">
                        {getFieldError(addMovieErrors, "genre")}
                      </span>
                    )}
                  </label>

                  <label className="sketch-field">
                    <span>Release Year</span>
                    <input
                      type="number"
                      className={
                        getFieldError(addMovieErrors, "releaseYear") ? "input-invalid" : ""
                      }
                      placeholder="Year"
                      value={addMovieForm.releaseYear}
                      onChange={(e) => {
                        setAddMovieForm({ ...addMovieForm, releaseYear: e.target.value });
                        clearFieldError(setAddMovieErrors, "releaseYear");
                      }}
                    />
                    {getFieldError(addMovieErrors, "releaseYear") && (
                      <span className="field-error">
                        {getFieldError(addMovieErrors, "releaseYear")}
                      </span>
                    )}
                  </label>

                  <label className="sketch-field">
                    <span>Duration (min) *</span>
                    <input
                      type="number"
                      step="1"
                      className={
                        getFieldError(addMovieErrors, "durationMinutes") ? "input-invalid" : ""
                      }
                      placeholder="e.g. 120"
                      value={addMovieForm.durationMinutes}
                      onChange={(e) => {
                        setAddMovieForm({
                          ...addMovieForm,
                          durationMinutes: e.target.value,
                        });
                        clearFieldError(setAddMovieErrors, "durationMinutes");
                      }}
                    />
                    {getFieldError(addMovieErrors, "durationMinutes") && (
                      <span className="field-error">
                        {getFieldError(addMovieErrors, "durationMinutes")}
                      </span>
                    )}
                  </label>

                  <label className="sketch-field">
                    <span>Rating (0–10)</span>
                    <input
                      type="number"
                      step="0.1"
                      className={getFieldError(addMovieErrors, "rating") ? "input-invalid" : ""}
                      placeholder="Rating (0-10)"
                      value={addMovieForm.rating}
                      onChange={(e) => {
                        setAddMovieForm({ ...addMovieForm, rating: e.target.value });
                        clearFieldError(setAddMovieErrors, "rating");
                      }}
                    />
                    {getFieldError(addMovieErrors, "rating") && (
                      <span className="field-error">
                        {getFieldError(addMovieErrors, "rating")}
                      </span>
                    )}
                  </label>

                  <label className="sketch-field">
                    <span>Country</span>
                    <input
                      className={getFieldError(addMovieErrors, "country") ? "input-invalid" : ""}
                      placeholder="Country"
                      value={addMovieForm.country}
                      onChange={(e) => {
                        setAddMovieForm({ ...addMovieForm, country: e.target.value });
                        clearFieldError(setAddMovieErrors, "country");
                      }}
                    />
                    {getFieldError(addMovieErrors, "country") && (
                      <span className="field-error">
                        {getFieldError(addMovieErrors, "country")}
                      </span>
                    )}
                  </label>

                  <label className="sketch-field">
                    <span>Tier</span>
                    <select
                      className="tier-select"
                      value={addMovieForm.requiredTier}
                      onChange={(e) =>
                        setAddMovieForm({
                          ...addMovieForm,
                          requiredTier: e.target.value,
                        })
                      }
                    >
                      <option value="Free">Tier: Free</option>
                      <option value="Standard">Tier: Standard</option>
                      <option value="Premium">Tier: Premium</option>
                    </select>
                  </label>

                  <label className="sketch-field">
                    <span>Poster URL</span>
                    <input
                      className={getFieldError(addMovieErrors, "posterUrl") ? "input-invalid" : ""}
                      placeholder="Poster URL"
                      value={addMovieForm.posterUrl}
                      onChange={(e) => {
                        setAddMovieForm({ ...addMovieForm, posterUrl: e.target.value });
                        clearFieldError(setAddMovieErrors, "posterUrl");
                      }}
                    />
                    {getFieldError(addMovieErrors, "posterUrl") && (
                      <span className="field-error">
                        {getFieldError(addMovieErrors, "posterUrl")}
                      </span>
                    )}
                  </label>

                  <label className="sketch-field span-two">
                    <span>Film URL</span>
                    <input
                      className={getFieldError(addMovieErrors, "filmUrl") ? "input-invalid" : ""}
                      placeholder="Film URL"
                      value={addMovieForm.filmUrl}
                      onChange={(e) => {
                        setAddMovieForm({ ...addMovieForm, filmUrl: e.target.value });
                        clearFieldError(setAddMovieErrors, "filmUrl");
                      }}
                    />
                    {getFieldError(addMovieErrors, "filmUrl") && (
                      <span className="field-error">
                        {getFieldError(addMovieErrors, "filmUrl")}
                      </span>
                    )}
                  </label>

                  <label className="sketch-field span-two">
                    <span>Short Description (max 300 chars)</span>
                    <input
                      className={
                        getFieldError(addMovieErrors, "shortDescription") ? "input-invalid" : ""
                      }
                      placeholder="Brief teaser for the movie card"
                      value={addMovieForm.shortDescription}
                      onChange={(e) => {
                        setAddMovieForm({
                          ...addMovieForm,
                          shortDescription: e.target.value,
                        });
                        clearFieldError(setAddMovieErrors, "shortDescription");
                      }}
                    />
                    {getFieldError(addMovieErrors, "shortDescription") && (
                      <span className="field-error">
                        {getFieldError(addMovieErrors, "shortDescription")}
                      </span>
                    )}
                  </label>

                  <label className="sketch-field span-two">
                    <span>Full Description</span>
                    <input
                      className={
                        getFieldError(addMovieErrors, "description") ? "input-invalid" : ""
                      }
                      placeholder="Description"
                      value={addMovieForm.description}
                      onChange={(e) => {
                        setAddMovieForm({ ...addMovieForm, description: e.target.value });
                        clearFieldError(setAddMovieErrors, "description");
                      }}
                    />
                    {getFieldError(addMovieErrors, "description") && (
                      <span className="field-error">
                        {getFieldError(addMovieErrors, "description")}
                      </span>
                    )}
                  </label>
                </div>
                <div className="add-film-footer">
                  <label className="checkbox-label">
                    <input
                      type="checkbox"
                      checked={addMovieForm.publishNow}
                      onChange={(e) =>
                        setAddMovieForm({ ...addMovieForm, publishNow: e.target.checked })
                      }
                    />
                    Publish immediately
                  </label>
                  <button type="submit" className="btn-primary" disabled={addingMovie}>
                    {addingMovie ? "Saving..." : "Save Film"}
                  </button>
                </div>
              </form>
            )}

            {/* Catalog Access Toggle */}
            <div className="catalog-mode-bar">
              <div className="catalog-tabs">
                <button
                  type="button"
                  className={catalogMode === "all" ? "btn-primary" : "btn-secondary"}
                  onClick={() => {
                    setCatalogMode("all");
                    setPage(1);
                  }}
                >
                  All Catalog
                </button>
                <button
                  type="button"
                  className={catalogMode === "available" ? "btn-primary" : "btn-secondary"}
                  onClick={() => {
                    setCatalogMode("available");
                    setPage(1);
                  }}
                >
                  Available for My Plan ({currentTier})
                </button>
                {canManageCatalog && (
                  <button
                    type="button"
                    className={catalogMode === "drafts" ? "btn-primary" : "btn-secondary"}
                    onClick={() => {
                      setCatalogMode("drafts");
                      setPage(1);
                    }}
                  >
                    Drafts (Unpublished)
                  </button>
                )}
              </div>
            </div>

            {/* Search & Filter Bar (for All Catalog mode) */}
            {catalogMode === "all" && (
              <form onSubmit={handleSearchSubmit} className="search-bar-form">
                <input
                  placeholder="Keyword (title/desc)..."
                  value={filters.key}
                  onChange={(e) => setFilters({ ...filters, key: e.target.value })}
                />
                <input
                  placeholder="Exact Title..."
                  value={filters.name}
                  onChange={(e) => setFilters({ ...filters, name: e.target.value })}
                />
                <input
                  placeholder="Genre..."
                  value={filters.genre}
                  onChange={(e) => setFilters({ ...filters, genre: e.target.value })}
                />
                <input
                  type="number"
                  placeholder="Year..."
                  value={filters.year}
                  onChange={(e) => setFilters({ ...filters, year: e.target.value })}
                />
                <input
                  placeholder="Country..."
                  value={filters.country}
                  onChange={(e) => setFilters({ ...filters, country: e.target.value })}
                />
                <div className="search-bar-actions">
                  <button type="submit" className="btn-primary">Search</button>
                  <button type="button" className="btn-secondary" onClick={handleResetFilters}>
                    Reset
                  </button>
                </div>
              </form>
            )}

            <div className="movies-grid">
              {loading ? (
                <p className="empty-text">Loading movies from API...</p>
              ) : movies.length === 0 ? (
                <p className="empty-text">
                  {catalogMode === "drafts"
                    ? "No unpublished drafts found."
                    : "No movies found for this filter."}
                </p>
              ) : (
                movies.map((m) => {
                  const mTier = normalizeTier(m.requiredTier);
                  const unlocked = canWatchMovie(m);

                  return (
                    <div key={m.id} className={`film-card ${unlocked ? "" : "locked"}`}>
                      <div
                        className="film-poster-box clickable"
                        onClick={() => handleOpenMovie(m)}
                        title="Open movie details"
                      >
                        <span className={`poster-tier-badge tier-${mTier.toLowerCase()}`}>
                          {unlocked ? mTier : `🔒 ${mTier}`}
                        </span>
                        <img
                          src={m.posterUrl}
                          alt={m.title}
                          referrerPolicy="no-referrer"
                          onError={(e) => {
                            e.currentTarget.onerror = null;
                            e.currentTarget.src = "https://placehold.co/400x600/fffcf9/b31a1a?text=No+Poster";
                          }}
                        />
                      </div>

                      <div
                        className="film-info-line film-title-line clickable"
                        onClick={() => handleOpenMovie(m)}
                        title={`${m.title} (${m.releaseYear})`}
                      >
                        <b>{m.title}</b> ({m.releaseYear})
                      </div>

                      <div className="film-info-line">
                        {m.genre} • {m.durationMinutes > 0 ? `${m.durationMinutes} min • ` : ""}⭐ {m.rating} • {m.country}
                      </div>

                      {m.shortDescription && (
                        <div className="film-short-desc" title={m.shortDescription}>
                          {m.shortDescription}
                        </div>
                      )}

                      <div className="card-actions">
                        {unlocked ? (
                          <button
                            type="button"
                            className="btn-primary btn-card-watch"
                            onClick={() => handleWatchMovie(m)}
                          >
                            ▶ Watch Now
                          </button>
                        ) : (
                          <button
                            type="button"
                            className="btn-upgrade-card"
                            onClick={handleOpenSubscriptions}
                          >
                            🔒 Unlock ({mTier})
                          </button>
                        )}

                        <button
                          type="button"
                          className="btn-open-movie"
                          onClick={() => handleOpenMovie(m)}
                        >
                          Details & Comments ({(m.comments || []).length})
                        </button>

                        {canManageCatalog && (
                          <button
                            type="button"
                            className="btn-secondary"
                            onClick={() => handleTogglePublish(m)}
                          >
                            {m.isPublished ? "Unpublish" : "Publish ✓"}
                          </button>
                        )}

                        {canDeleteMovie && (
                          <button
                            type="button"
                            className="btn-remove"
                            onClick={() => handleRemove(m.id)}
                          >
                            Remove ✕
                          </button>
                        )}
                      </div>
                    </div>
                  );
                })
              )}
            </div>

            {/* Pagination Bar */}
            {catalogMode === "all" && (
              <div className="pagination-bar">
                <button
                  type="button"
                  className="btn-secondary"
                  disabled={page <= 1 || loading}
                  onClick={() => setPage((p) => Math.max(1, p - 1))}
                >
                  ← Prev
                </button>

                <span className="pagination-info">
                  Page <b>{page}</b> of <b>{totalPages}</b> (Total: {totalCount})
                </span>

                <div className="pagination-right">
                  <select
                    className="page-size-select"
                    value={pageSize}
                    onChange={(e) => {
                      setPageSize(Number(e.target.value));
                      setPage(1);
                    }}
                  >
                    <option value={3}>3 / page</option>
                    <option value={6}>6 / page</option>
                    <option value={9}>9 / page</option>
                    <option value={12}>12 / page</option>
                  </select>

                  <button
                    type="button"
                    className="btn-secondary"
                    disabled={page >= totalPages || loading}
                    onClick={() => setPage((p) => Math.min(totalPages, p + 1))}
                  >
                    Next →
                  </button>
                </div>
              </div>
            )}
          </>
        )}
      </div>
    </div>
  );
}