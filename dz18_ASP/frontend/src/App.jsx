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

function clearScheduleHash() {
  if (window.location.hash === "#schedule") {
    window.history.replaceState(
      null,
      "",
      window.location.pathname + window.location.search
    );
  }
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
    const msg = Array.isArray(data)
      ? data.map((e) => e.errorMessage || e.ErrorMessage).join(" | ")
      : data?.errors
      ? Object.values(data.errors).flat().join(" | ")
      : data?.message
      ? data.message
      : typeof data === "string" && data
      ? data
      : `Error ${res.status}`;
    throw new Error(msg.startsWith("Error ") ? msg : `HTTP ${res.status}: ${msg}`);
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

  // Views & Modals
  const [showAdd, setShowAdd] = useState(false);
  const [selectedMovie, setSelectedMovie] = useState(null);
  const [commentText, setCommentText] = useState("");
  const [showProfile, setShowProfile] = useState(false);
  const [showSubscriptions, setShowSubscriptions] = useState(false);
  const [profileData, setProfileData] = useState(null);

  const currentTier = normalizeTier(mySub?.tier || mySub?.planTier || mySub?.planName);
  const canManageCatalog = auth?.role === "Admin" || auth?.role === "Manager";
  const canDeleteMovie = auth?.role === "Admin";

  const showAlert = useCallback((type, text, scrollTop = false) => {
    setMsg({ type, text });
    if (scrollTop) {
      window.scrollTo({ top: 0, behavior: "smooth" });
    }
  }, []);

  useEffect(() => {
    const onExpired = () => {
      setAuth(null);
      setSelectedMovie(null);
      setShowProfile(false);
      setShowSubscriptions(false);
      setShowSchedule(false);
      setSessions([]);
      setAllMoviesOptions([]);
      setMovieSessions([]);
      clearScheduleHash();
      setMsg({ type: "error", text: "Session expired. Please log in again." });
    };
    window.addEventListener("auth-expired", onExpired);
    return () => window.removeEventListener("auth-expired", onExpired);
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
      setMovieSessionsError(err.message);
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
    setSelectedMovie(null);
    setShowProfile(false);
    setShowSubscriptions(false);
    setShowSchedule(false);
    clearScheduleHash();
  };

  const handleOpenSchedule = () => {
    setMsg({ type: "", text: "" });
    setSelectedMovie(null);
    setShowProfile(false);
    setShowSubscriptions(false);
    setShowSchedule(true);
    window.history.replaceState(null, "", "#schedule");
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
    setSelectedMovie(null);
    setShowProfile(false);
    setShowSubscriptions(false);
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
    setSelectedMovie(null);
    setShowProfile(false);
    setShowSubscriptions(false);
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
      if (selectedMovie?.id === session.movieId) {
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
    const form = new FormData(e.target);
    const publishNow = form.get("publishNow") === "on";
    const data = Object.fromEntries(form);
    delete data.publishNow;
    data.releaseYear = Number(data.releaseYear);
    data.rating = Number(data.rating);

    try {
      const created = await api("/Movie", "POST", data);
      if (publishNow && created?.id) {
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
      e.target.reset();
      await Promise.all([loadMovies(), loadMovieOptions()]);
    } catch (err) {
      showAlert("error", err.message, true);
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
      if (selectedMovie?.id === id) {
        setSelectedMovie(null);
        setMovieSessions([]);
      }
      showAlert("success", `Film #${id} deleted successfully.`, true);
      await Promise.all([loadMovies(), loadMovieOptions()]);
    } catch (err) {
      showAlert("error", err.message, true);
    }
  };

  const handleOpenMovie = async (movieOrId) => {
    setMsg({ type: "", text: "" });
    setCommentText("");
    setShowProfile(false);
    setShowSubscriptions(false);
    setShowSchedule(false);
    clearScheduleHash();

    const movieId = typeof movieOrId === "object" ? movieOrId.id : Number(movieOrId);
    if (typeof movieOrId === "object") {
      setSelectedMovie(movieOrId);
    } else {
      const cached =
        movies.find((m) => m.id === movieId) ||
        allMoviesOptions.find((m) => m.id === movieId) ||
        null;
      setSelectedMovie(
        cached || {
          id: movieId,
          title: "Loading...",
          comments: [],
          releaseYear: "",
          genre: "",
          rating: "",
          country: "",
          description: "",
          posterUrl: "",
          requiredTier: "Free",
        }
      );
    }

    const [movieResult] = await Promise.allSettled([
      api(`/Movie/${movieId}`),
      loadSelectedMovieSessions(movieId),
    ]);

    if (movieResult.status === "fulfilled") {
      setSelectedMovie(movieResult.value);
    } else {
      showAlert(
        "error",
        movieResult.reason?.message || "Failed to load movie.",
        true
      );
    }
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
    setSelectedMovie(null);
    setShowSubscriptions(false);
    setShowSchedule(false);
    clearScheduleHash();
    setShowProfile(true);
    try {
      const info = await api("/Profile/GetUser");
      setProfileData(info);
    } catch (err) {
      setMsg({ type: "error", text: err.message });
    }
  };

  const handleOpenSubscriptions = () => {
    setMsg({ type: "", text: "" });
    setSelectedMovie(null);
    setShowProfile(false);
    setShowSchedule(false);
    clearScheduleHash();
    setShowSubscriptions(true);
    loadSubscriptionData();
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
      setSelectedMovie(null);
      setShowProfile(false);
      setShowSubscriptions(false);
      setShowSchedule(false);
      setShowSessionForm(false);
      setEditingSessionId(null);
      setSessions([]);
      setAllMoviesOptions([]);
      setMovieSessions([]);
      setMySub(null);
      clearScheduleHash();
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
            {selectedMovie || showProfile || showSubscriptions || showSchedule ? (
              <button className="btn-add-film" onClick={handleBackToMovies}>
                ← Back to Movies
              </button>
            ) : (
              canManageCatalog && (
                <button className="btn-add-film" onClick={() => setShowAdd(!showAdd)}>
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
              <p><b>Email:</b> {auth.email || "—"}</p>
              <p><b>Login:</b> {profileData?.login || auth.uniqueName || "—"}</p>
              <p><b>Display Name:</b> {profileData?.displayName || "—"}</p>
              <p><b>Role:</b> {auth.role}</p>
              <p>
                <b>Subscription:</b> {mySub?.planName || currentTier}
                {mySub?.daysRemaining > 0 ? ` (${mySub.daysRemaining} days left)` : ""}
              </p>
              <p><b>User ID:</b> {auth.id}</p>
            </div>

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
        ) : selectedMovie ? (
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
                  <span className="meta-pill">⭐ {selectedMovie.rating} / 10</span>
                  <span className="meta-pill">Country: {selectedMovie.country}</span>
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
        ) : (
          <>
            {showAdd && canManageCatalog && (
              <form onSubmit={handleAddMovie} className="add-film-form">
                <div className="form-grid">
                  <input name="title" placeholder="Title" required />
                  <input name="genre" placeholder="Genre" required />
                  <input name="releaseYear" type="number" defaultValue={2024} placeholder="Year" required />
                  <input name="rating" type="number" step="0.1" defaultValue={8.5} placeholder="Rating (0-10)" required />
                  <input name="country" placeholder="Country" required />
                  <select name="requiredTier" defaultValue="Free" className="tier-select">
                    <option value="Free">Tier: Free</option>
                    <option value="Standard">Tier: Standard</option>
                    <option value="Premium">Tier: Premium</option>
                  </select>
                  <input name="posterUrl" placeholder="Poster URL" required />
                  <input name="filmUrl" placeholder="Film URL" required />
                  <input name="description" placeholder="Description" className="span-two" />
                </div>
                <div className="add-film-footer">
                  <label className="checkbox-label">
                    <input type="checkbox" name="publishNow" defaultChecked />
                    Publish immediately
                  </label>
                  <button type="submit" className="btn-primary">Save Film</button>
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
                        {m.genre} • ⭐ {m.rating} • {m.country}
                      </div>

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